using EstoqueApi.Data;
using EstoqueApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EstoqueApi.Services;

public class EstoqueService
{
    private readonly AppDbContext _db;

    public EstoqueService(AppDbContext db) => _db = db;

    public Task<Resultado<MovimentacaoResponse>> EntradaAsync(int produtoId, MovimentacaoRequest req, CancellationToken ct = default)
        => MovimentarAsync(produtoId, TipoMovimentacao.Entrada, req, ct);

    public Task<Resultado<MovimentacaoResponse>> SaidaAsync(int produtoId, MovimentacaoRequest req, CancellationToken ct = default)
        => MovimentarAsync(produtoId, TipoMovimentacao.Saida, req, ct);

    /// <summary>Ajuste de inventário: <paramref name="req"/>.Quantidade é o saldo contado fisicamente.</summary>
    public Task<Resultado<MovimentacaoResponse>> AjusteAsync(int produtoId, MovimentacaoRequest req, CancellationToken ct = default)
        => MovimentarAsync(produtoId, TipoMovimentacao.Ajuste, req, ct);

    private async Task<Resultado<MovimentacaoResponse>> MovimentarAsync(
        int produtoId, TipoMovimentacao tipo, MovimentacaoRequest req, CancellationToken ct)
    {
        if (tipo == TipoMovimentacao.Ajuste ? req.Quantidade < 0 : req.Quantidade <= 0)
            return Resultado<MovimentacaoResponse>.Falha(TipoErro.Validacao,
                tipo == TipoMovimentacao.Ajuste ? "O saldo contado não pode ser negativo." : "A quantidade deve ser maior que zero.");

        if (req.CustoUnitario.HasValue && req.CustoUnitario.Value < 0)
            return Resultado<MovimentacaoResponse>.Falha(TipoErro.Validacao, "O custo unitário não pode ser negativo.");

        if (req.CustoUnitario.HasValue && tipo != TipoMovimentacao.Entrada)
            return Resultado<MovimentacaoResponse>.Falha(TipoErro.Validacao, "O custo unitário só pode ser informado em entradas.");

        Produto? produto = await _db.Produtos.FirstOrDefaultAsync(p => p.Id == produtoId && p.Ativo, ct);
        if (produto is null)
            return Resultado<MovimentacaoResponse>.Falha(TipoErro.NaoEncontrado, $"Produto {produtoId} não encontrado.");

        int saldoAnterior = produto.EstoqueAtual;
        int saldoPosterior;
        int quantidade;

        switch (tipo)
        {
            case TipoMovimentacao.Entrada:
                quantidade = req.Quantidade;
                saldoPosterior = saldoAnterior + quantidade;
                if (req.CustoUnitario.HasValue)
                    produto.PrecoCusto = CalcularCustoMedio(saldoAnterior, produto.PrecoCusto, quantidade, req.CustoUnitario.Value);
                break;

            case TipoMovimentacao.Saida:
                quantidade = req.Quantidade;
                if (quantidade > saldoAnterior)
                    return Resultado<MovimentacaoResponse>.Falha(TipoErro.Conflito,
                        $"Estoque insuficiente para {produto.Sku}: saldo {saldoAnterior}, saída solicitada {quantidade}.");
                saldoPosterior = saldoAnterior - quantidade;
                break;

            default: // Ajuste
                saldoPosterior = req.Quantidade;
                quantidade = saldoPosterior - saldoAnterior;
                if (quantidade == 0)
                    return Resultado<MovimentacaoResponse>.Falha(TipoErro.Validacao, "O saldo contado é igual ao saldo atual; nada a ajustar.");
                break;
        }

        var mov = new Movimentacao
        {
            ProdutoId = produto.Id,
            Tipo = tipo,
            Quantidade = quantidade,
            SaldoAnterior = saldoAnterior,
            SaldoPosterior = saldoPosterior,
            CustoUnitario = tipo == TipoMovimentacao.Entrada ? req.CustoUnitario : null,
            Observacao = req.Observacao?.Trim(),
        };

        produto.EstoqueAtual = saldoPosterior;
        produto.AtualizadoEm = DateTime.UtcNow;
        _db.Movimentacoes.Add(mov);

        // Produto e movimentação são gravados no mesmo SaveChanges, ou seja, na mesma transação.
        await _db.SaveChangesAsync(ct);
        return Resultado<MovimentacaoResponse>.Ok(MovimentacaoResponse.De(mov));
    }

    /// <summary>Custo médio ponderado: (saldo × custo atual + quantidade × custo da entrada) ÷ novo saldo.</summary>
    public static decimal CalcularCustoMedio(int saldoAtual, decimal custoAtual, int quantidadeEntrada, decimal custoEntrada)
    {
        int novoSaldo = saldoAtual + quantidadeEntrada;
        if (novoSaldo <= 0) return custoEntrada;
        decimal total = saldoAtual * custoAtual + quantidadeEntrada * custoEntrada;
        return Math.Round(total / novoSaldo, 4);
    }

    public async Task<Resultado<IReadOnlyList<MovimentacaoResponse>>> HistoricoAsync(
        int produtoId, DateTime? de, DateTime? ate, CancellationToken ct = default)
    {
        if (!await _db.Produtos.AnyAsync(p => p.Id == produtoId, ct))
            return Resultado<IReadOnlyList<MovimentacaoResponse>>.Falha(TipoErro.NaoEncontrado, $"Produto {produtoId} não encontrado.");

        IQueryable<Movimentacao> query = _db.Movimentacoes.AsNoTracking().Where(m => m.ProdutoId == produtoId);
        if (de.HasValue) query = query.Where(m => m.Data >= de.Value);
        if (ate.HasValue) query = query.Where(m => m.Data <= ate.Value);

        List<Movimentacao> lista = await query.OrderByDescending(m => m.Data).ThenByDescending(m => m.Id).ToListAsync(ct);
        return Resultado<IReadOnlyList<MovimentacaoResponse>>.Ok(lista.Select(MovimentacaoResponse.De).ToList());
    }

    public async Task<ResumoEstoque> ResumoAsync(CancellationToken ct = default)
    {
        List<Produto> ativos = await _db.Produtos.AsNoTracking().Where(p => p.Ativo).ToListAsync(ct);
        return new ResumoEstoque(
            TotalProdutosAtivos: ativos.Count,
            TotalItensEmEstoque: ativos.Sum(p => p.EstoqueAtual),
            ValorEmEstoqueCusto: ativos.Sum(p => p.EstoqueAtual * p.PrecoCusto),
            ValorEmEstoqueVenda: ativos.Sum(p => p.EstoqueAtual * p.PrecoVenda),
            ProdutosAbaixoDoMinimo: ativos.Count(p => p.AbaixoDoMinimo));
    }

    /// <summary>Produtos no estoque mínimo ou abaixo, com sugestão de compra para chegar ao dobro do mínimo.</summary>
    public async Task<IReadOnlyList<ItemReposicao>> ReposicaoAsync(CancellationToken ct = default)
    {
        List<Produto> lista = await _db.Produtos.AsNoTracking()
            .Where(p => p.Ativo && p.EstoqueAtual <= p.EstoqueMinimo)
            .OrderBy(p => p.EstoqueAtual - p.EstoqueMinimo)
            .ToListAsync(ct);

        return lista
            .Select(p => new ItemReposicao(p.Id, p.Sku, p.Nome, p.EstoqueAtual, p.EstoqueMinimo,
                SugestaoCompra: Math.Max(p.EstoqueMinimo * 2 - p.EstoqueAtual, 1)))
            .ToList();
    }
}

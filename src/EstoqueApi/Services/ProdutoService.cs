using EstoqueApi.Data;
using EstoqueApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EstoqueApi.Services;

public class ProdutoService
{
    private readonly AppDbContext _db;

    public ProdutoService(AppDbContext db) => _db = db;

    public async Task<Pagina<ProdutoResponse>> ListarAsync(
        string? busca, string? categoria, bool somenteAbaixoDoMinimo, int pagina, int tamanhoPagina, CancellationToken ct = default)
    {
        pagina = Math.Max(1, pagina);
        tamanhoPagina = Math.Clamp(tamanhoPagina, 1, 100);

        IQueryable<Produto> query = _db.Produtos.AsNoTracking().Where(p => p.Ativo);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            string termo = busca.Trim().ToLower();
            query = query.Where(p => p.Nome.ToLower().Contains(termo) || p.Sku.ToLower().Contains(termo));
        }
        if (!string.IsNullOrWhiteSpace(categoria))
            query = query.Where(p => p.Categoria == categoria);
        if (somenteAbaixoDoMinimo)
            query = query.Where(p => p.EstoqueAtual <= p.EstoqueMinimo);

        int total = await query.CountAsync(ct);
        List<Produto> itens = await query
            .OrderBy(p => p.Nome)
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync(ct);

        return new Pagina<ProdutoResponse>(itens.Select(ProdutoResponse.De).ToList(), pagina, tamanhoPagina, total);
    }

    public async Task<Resultado<ProdutoResponse>> ObterAsync(int id, CancellationToken ct = default)
    {
        Produto? produto = await _db.Produtos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.Ativo, ct);
        return produto is null
            ? Resultado<ProdutoResponse>.Falha(TipoErro.NaoEncontrado, $"Produto {id} não encontrado.")
            : Resultado<ProdutoResponse>.Ok(ProdutoResponse.De(produto));
    }

    public async Task<Resultado<ProdutoResponse>> CriarAsync(ProdutoRequest req, CancellationToken ct = default)
    {
        Erro? erro = Validar(req);
        if (erro is not null) return erro;

        string sku = NormalizarSku(req.Sku);
        if (await _db.Produtos.AnyAsync(p => p.Sku == sku, ct))
            return Resultado<ProdutoResponse>.Falha(TipoErro.Conflito, $"Já existe um produto com o SKU {sku}.");

        var produto = new Produto
        {
            Sku = sku,
            Nome = req.Nome.Trim(),
            Descricao = req.Descricao?.Trim(),
            Categoria = string.IsNullOrWhiteSpace(req.Categoria) ? "Geral" : req.Categoria.Trim(),
            PrecoCusto = req.PrecoCusto,
            PrecoVenda = req.PrecoVenda,
            EstoqueMinimo = req.EstoqueMinimo,
        };
        _db.Produtos.Add(produto);
        await _db.SaveChangesAsync(ct);
        return Resultado<ProdutoResponse>.Ok(ProdutoResponse.De(produto));
    }

    public async Task<Resultado<ProdutoResponse>> AtualizarAsync(int id, ProdutoRequest req, CancellationToken ct = default)
    {
        Erro? erro = Validar(req);
        if (erro is not null) return erro;

        Produto? produto = await _db.Produtos.FirstOrDefaultAsync(p => p.Id == id && p.Ativo, ct);
        if (produto is null) return Resultado<ProdutoResponse>.Falha(TipoErro.NaoEncontrado, $"Produto {id} não encontrado.");

        string sku = NormalizarSku(req.Sku);
        if (sku != produto.Sku && await _db.Produtos.AnyAsync(p => p.Sku == sku, ct))
            return Resultado<ProdutoResponse>.Falha(TipoErro.Conflito, $"Já existe um produto com o SKU {sku}.");

        produto.Sku = sku;
        produto.Nome = req.Nome.Trim();
        produto.Descricao = req.Descricao?.Trim();
        produto.Categoria = string.IsNullOrWhiteSpace(req.Categoria) ? "Geral" : req.Categoria.Trim();
        produto.PrecoCusto = req.PrecoCusto;
        produto.PrecoVenda = req.PrecoVenda;
        produto.EstoqueMinimo = req.EstoqueMinimo;
        produto.AtualizadoEm = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Resultado<ProdutoResponse>.Ok(ProdutoResponse.De(produto));
    }

    /// <summary>Exclusão lógica: o produto deixa de aparecer, mas o histórico de movimentações é preservado.</summary>
    public async Task<Resultado<bool>> DesativarAsync(int id, CancellationToken ct = default)
    {
        Produto? produto = await _db.Produtos.FirstOrDefaultAsync(p => p.Id == id && p.Ativo, ct);
        if (produto is null) return Resultado<bool>.Falha(TipoErro.NaoEncontrado, $"Produto {id} não encontrado.");
        if (produto.EstoqueAtual > 0)
            return Resultado<bool>.Falha(TipoErro.Conflito, "Não é possível desativar um produto com saldo em estoque. Faça a baixa antes.");

        produto.Ativo = false;
        produto.AtualizadoEm = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Resultado<bool>.Ok(true);
    }

    private static string NormalizarSku(string sku) => sku.Trim().ToUpperInvariant();

    internal static Erro? Validar(ProdutoRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Sku)) return new Erro(TipoErro.Validacao, "O SKU é obrigatório.");
        if (req.Sku.Trim().Length > 40) return new Erro(TipoErro.Validacao, "O SKU deve ter no máximo 40 caracteres.");
        if (string.IsNullOrWhiteSpace(req.Nome)) return new Erro(TipoErro.Validacao, "O nome é obrigatório.");
        if (req.Nome.Trim().Length > 150) return new Erro(TipoErro.Validacao, "O nome deve ter no máximo 150 caracteres.");
        if (req.PrecoCusto < 0 || req.PrecoVenda < 0) return new Erro(TipoErro.Validacao, "Os preços não podem ser negativos.");
        if (req.PrecoVenda < req.PrecoCusto) return new Erro(TipoErro.Validacao, "O preço de venda não pode ser menor que o custo.");
        if (req.EstoqueMinimo < 0) return new Erro(TipoErro.Validacao, "O estoque mínimo não pode ser negativo.");
        return null;
    }
}

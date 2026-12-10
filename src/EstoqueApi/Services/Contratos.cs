using EstoqueApi.Domain;

namespace EstoqueApi.Services;

public sealed record ProdutoRequest(
    string Sku,
    string Nome,
    string? Descricao,
    string? Categoria,
    decimal PrecoCusto,
    decimal PrecoVenda,
    int EstoqueMinimo);

public sealed record ProdutoResponse(
    int Id,
    string Sku,
    string Nome,
    string? Descricao,
    string Categoria,
    decimal PrecoCusto,
    decimal PrecoVenda,
    decimal MargemPercentual,
    int EstoqueAtual,
    int EstoqueMinimo,
    bool AbaixoDoMinimo,
    bool Ativo)
{
    public static ProdutoResponse De(Produto p) => new(
        p.Id, p.Sku, p.Nome, p.Descricao, p.Categoria, p.PrecoCusto, p.PrecoVenda,
        p.MargemPercentual, p.EstoqueAtual, p.EstoqueMinimo, p.AbaixoDoMinimo, p.Ativo);
}

/// <param name="Quantidade">Quantidade da entrada/saída, ou o saldo contado no caso de ajuste.</param>
/// <param name="CustoUnitario">Opcional, apenas para entradas: atualiza o custo médio.</param>
public sealed record MovimentacaoRequest(int Quantidade, decimal? CustoUnitario, string? Observacao);

public sealed record MovimentacaoResponse(
    int Id,
    int ProdutoId,
    string Tipo,
    int Quantidade,
    int SaldoAnterior,
    int SaldoPosterior,
    decimal? CustoUnitario,
    string? Observacao,
    DateTime Data)
{
    public static MovimentacaoResponse De(Movimentacao m) => new(
        m.Id, m.ProdutoId, m.Tipo.ToString(), m.Quantidade, m.SaldoAnterior, m.SaldoPosterior,
        m.CustoUnitario, m.Observacao, m.Data);
}

public sealed record Pagina<T>(IReadOnlyList<T> Itens, int NumeroPagina, int TamanhoPagina, int Total)
{
    public int TotalPaginas => TamanhoPagina == 0 ? 0 : (int)Math.Ceiling(Total / (double)TamanhoPagina);
}

public sealed record ResumoEstoque(
    int TotalProdutosAtivos,
    int TotalItensEmEstoque,
    decimal ValorEmEstoqueCusto,
    decimal ValorEmEstoqueVenda,
    int ProdutosAbaixoDoMinimo);

public sealed record ItemReposicao(int ProdutoId, string Sku, string Nome, int EstoqueAtual, int EstoqueMinimo, int SugestaoCompra);

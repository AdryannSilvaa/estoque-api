using EstoqueApi.Services;

namespace EstoqueApi.Endpoints;

public static class ProdutoEndpoints
{
    public static RouteGroupBuilder MapProdutos(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder g = app.MapGroup("/api/produtos").WithTags("Produtos");

        g.MapGet("/", async (ProdutoService s, string? busca, string? categoria, bool? abaixoDoMinimo,
                int? pagina, int? tamanhoPagina, CancellationToken ct) =>
            Results.Ok(await s.ListarAsync(busca, categoria, abaixoDoMinimo ?? false, pagina ?? 1, tamanhoPagina ?? 20, ct)))
            .WithSummary("Lista produtos ativos com busca, filtro e paginação")
            .Produces<Pagina<ProdutoResponse>>();

        g.MapGet("/{id:int}", async (int id, ProdutoService s, CancellationToken ct) =>
            (await s.ObterAsync(id, ct)).ParaHttp(v => Results.Ok(v)))
            .WithName("ObterProduto")
            .WithSummary("Detalhes de um produto")
            .Produces<ProdutoResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        g.MapPost("/", async (ProdutoRequest req, ProdutoService s, CancellationToken ct) =>
            (await s.CriarAsync(req, ct)).ParaHttp(p => Results.CreatedAtRoute("ObterProduto", new { id = p.Id }, p)))
            .WithSummary("Cadastra um produto")
            .Produces<ProdutoResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        g.MapPut("/{id:int}", async (int id, ProdutoRequest req, ProdutoService s, CancellationToken ct) =>
            (await s.AtualizarAsync(id, req, ct)).ParaHttp(v => Results.Ok(v)))
            .WithSummary("Atualiza os dados cadastrais (o saldo só muda por movimentações)")
            .Produces<ProdutoResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        g.MapDelete("/{id:int}", async (int id, ProdutoService s, CancellationToken ct) =>
            (await s.DesativarAsync(id, ct)).ParaHttp(_ => Results.NoContent()))
            .WithSummary("Desativa o produto (exclusão lógica)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return g;
    }
}

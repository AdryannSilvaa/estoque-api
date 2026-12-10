using EstoqueApi.Services;

namespace EstoqueApi.Endpoints;

public static class EstoqueEndpoints
{
    public static RouteGroupBuilder MapEstoque(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder g = app.MapGroup("/api").WithTags("Estoque");

        g.MapPost("/produtos/{id:int}/entradas", async (int id, MovimentacaoRequest req, EstoqueService s, CancellationToken ct) =>
            (await s.EntradaAsync(id, req, ct)).ParaHttp(m => Results.Created($"/api/produtos/{id}/movimentacoes", m)))
            .WithSummary("Registra uma entrada (compra, devolução...). Se informado, o custo unitário atualiza o custo médio")
            .Produces<MovimentacaoResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        g.MapPost("/produtos/{id:int}/saidas", async (int id, MovimentacaoRequest req, EstoqueService s, CancellationToken ct) =>
            (await s.SaidaAsync(id, req, ct)).ParaHttp(m => Results.Created($"/api/produtos/{id}/movimentacoes", m)))
            .WithSummary("Registra uma saída (venda, consumo...). Não permite saldo negativo")
            .Produces<MovimentacaoResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        g.MapPost("/produtos/{id:int}/ajustes", async (int id, MovimentacaoRequest req, EstoqueService s, CancellationToken ct) =>
            (await s.AjusteAsync(id, req, ct)).ParaHttp(m => Results.Created($"/api/produtos/{id}/movimentacoes", m)))
            .WithSummary("Ajuste de inventário: informe em 'quantidade' o saldo contado fisicamente")
            .Produces<MovimentacaoResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        g.MapGet("/produtos/{id:int}/movimentacoes", async (int id, DateTime? de, DateTime? ate, EstoqueService s, CancellationToken ct) =>
            (await s.HistoricoAsync(id, de, ate, ct)).ParaHttp(v => Results.Ok(v)))
            .WithSummary("Histórico de movimentações (kardex) do produto")
            .Produces<IReadOnlyList<MovimentacaoResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        g.MapGet("/relatorios/resumo", async (EstoqueService s, CancellationToken ct) => Results.Ok(await s.ResumoAsync(ct)))
            .WithSummary("Totais do estoque: itens, valor a custo e a preço de venda")
            .Produces<ResumoEstoque>();

        g.MapGet("/relatorios/reposicao", async (EstoqueService s, CancellationToken ct) => Results.Ok(await s.ReposicaoAsync(ct)))
            .WithSummary("Produtos no estoque mínimo ou abaixo, com sugestão de compra")
            .Produces<IReadOnlyList<ItemReposicao>>();

        return g;
    }
}

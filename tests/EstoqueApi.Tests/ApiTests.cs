using System.Net;
using System.Net.Http.Json;
using EstoqueApi.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace EstoqueApi.Tests;

/// <summary>Sobe a API em memória (sem PostgreSQL) e testa as rotas HTTP de ponta a ponta.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public ApiFactory()
    {
        // Lidas pelo WebApplication.CreateBuilder antes do Program configurar o banco.
        Environment.SetEnvironmentVariable("Database__Provider", "InMemory");
        Environment.SetEnvironmentVariable("Database__Name", "api-tests-" + Guid.NewGuid());
        Environment.SetEnvironmentVariable("Database__DadosDeExemplo", "false");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:Provider", "InMemory");
        builder.UseSetting("Database:DadosDeExemplo", "false");
    }
}

public class ApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _http;

    public ApiTests(ApiFactory factory) => _http = factory.CreateClient();

    private async Task<ProdutoResponse> CriarProduto(string sku)
    {
        var resp = await _http.PostAsJsonAsync("/api/produtos",
            new ProdutoRequest(sku, $"Produto {sku}", null, "Testes", 10m, 20m, 2));
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        return (await resp.Content.ReadFromJsonAsync<ProdutoResponse>())!;
    }

    [Fact]
    public async Task Health_check_responde()
    {
        var resp = await _http.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Fluxo_completo_de_cadastro_entrada_e_saida()
    {
        ProdutoResponse p = await CriarProduto("FLUXO-1");

        var entrada = await _http.PostAsJsonAsync($"/api/produtos/{p.Id}/entradas", new MovimentacaoRequest(10, null, null));
        Assert.Equal(HttpStatusCode.Created, entrada.StatusCode);

        var saida = await _http.PostAsJsonAsync($"/api/produtos/{p.Id}/saidas", new MovimentacaoRequest(4, null, null));
        Assert.Equal(HttpStatusCode.Created, saida.StatusCode);

        var atual = await _http.GetFromJsonAsync<ProdutoResponse>($"/api/produtos/{p.Id}");
        Assert.Equal(6, atual!.EstoqueAtual);

        var historico = await _http.GetFromJsonAsync<List<MovimentacaoResponse>>($"/api/produtos/{p.Id}/movimentacoes");
        Assert.Equal(2, historico!.Count);
    }

    [Fact]
    public async Task Sku_duplicado_retorna_409()
    {
        await CriarProduto("DUP-1");
        var resp = await _http.PostAsJsonAsync("/api/produtos",
            new ProdutoRequest("dup-1", "Outro", null, null, 1m, 2m, 0));
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Saida_sem_saldo_retorna_409_com_problem_details()
    {
        ProdutoResponse p = await CriarProduto("SEM-SALDO");
        var resp = await _http.PostAsJsonAsync($"/api/produtos/{p.Id}/saidas", new MovimentacaoRequest(1, null, null));

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        Assert.Equal("application/problem+json", resp.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Produto_inexistente_retorna_404()
    {
        var resp = await _http.GetAsync("/api/produtos/999999");
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }
}

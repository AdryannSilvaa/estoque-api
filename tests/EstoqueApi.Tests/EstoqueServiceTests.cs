using EstoqueApi.Data;
using EstoqueApi.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EstoqueApi.Tests;

public class EstoqueServiceTests
{
    private static AppDbContext NovoBanco()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static async Task<int> CriarProduto(AppDbContext db, decimal custo = 10m, int minimo = 2)
    {
        var r = await new ProdutoService(db).CriarAsync(new ProdutoRequest("sku-1", "Produto teste", null, null, custo, custo * 2, minimo));
        Assert.True(r.Sucesso, r.Erro?.Mensagem);
        return r.Valor!.Id;
    }

    [Fact]
    public async Task Entrada_aumenta_saldo_e_registra_historico()
    {
        using var db = NovoBanco();
        int id = await CriarProduto(db);
        var s = new EstoqueService(db);

        var r = await s.EntradaAsync(id, new MovimentacaoRequest(10, null, "Compra"));

        Assert.True(r.Sucesso);
        Assert.Equal(0, r.Valor!.SaldoAnterior);
        Assert.Equal(10, r.Valor.SaldoPosterior);
        Assert.Equal(10, (await db.Produtos.FindAsync(id))!.EstoqueAtual);
    }

    [Fact]
    public async Task Saida_maior_que_o_saldo_retorna_conflito_e_nao_altera_estoque()
    {
        using var db = NovoBanco();
        int id = await CriarProduto(db);
        var s = new EstoqueService(db);
        await s.EntradaAsync(id, new MovimentacaoRequest(3, null, null));

        var r = await s.SaidaAsync(id, new MovimentacaoRequest(5, null, null));

        Assert.False(r.Sucesso);
        Assert.Equal(TipoErro.Conflito, r.Erro!.Tipo);
        Assert.Equal(3, (await db.Produtos.FindAsync(id))!.EstoqueAtual);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Quantidade_invalida_e_rejeitada(int quantidade)
    {
        using var db = NovoBanco();
        int id = await CriarProduto(db);

        var r = await new EstoqueService(db).EntradaAsync(id, new MovimentacaoRequest(quantidade, null, null));

        Assert.Equal(TipoErro.Validacao, r.Erro!.Tipo);
    }

    [Fact]
    public async Task Ajuste_define_saldo_contado_e_registra_a_diferenca()
    {
        using var db = NovoBanco();
        int id = await CriarProduto(db);
        var s = new EstoqueService(db);
        await s.EntradaAsync(id, new MovimentacaoRequest(10, null, null));

        var r = await s.AjusteAsync(id, new MovimentacaoRequest(7, null, "Inventário"));

        Assert.True(r.Sucesso);
        Assert.Equal(-3, r.Valor!.Quantidade);
        Assert.Equal(7, r.Valor.SaldoPosterior);
    }

    [Fact]
    public async Task Entrada_com_custo_recalcula_custo_medio()
    {
        using var db = NovoBanco();
        int id = await CriarProduto(db, custo: 10m);
        var s = new EstoqueService(db);
        await s.EntradaAsync(id, new MovimentacaoRequest(10, 10m, null));

        await s.EntradaAsync(id, new MovimentacaoRequest(10, 20m, null));

        Assert.Equal(15m, (await db.Produtos.FindAsync(id))!.PrecoCusto);
    }

    [Theory]
    [InlineData(0, 0, 5, 12, 12)]
    [InlineData(10, 10, 10, 20, 15)]
    [InlineData(3, 9, 1, 13, 10)]
    public void Calcula_custo_medio_ponderado(int saldo, int custo, int qtd, int custoEntrada, int esperado)
        => Assert.Equal((decimal)esperado, EstoqueService.CalcularCustoMedio(saldo, custo, qtd, custoEntrada));

    [Fact]
    public async Task Relatorio_de_reposicao_lista_produtos_no_minimo()
    {
        using var db = NovoBanco();
        int id = await CriarProduto(db, minimo: 5);
        var s = new EstoqueService(db);
        await s.EntradaAsync(id, new MovimentacaoRequest(4, null, null));

        var itens = await s.ReposicaoAsync();

        var item = Assert.Single(itens);
        Assert.Equal(6, item.SugestaoCompra); // 2 × mínimo (10) − saldo (4)
    }

    [Fact]
    public async Task Nao_desativa_produto_com_saldo()
    {
        using var db = NovoBanco();
        int id = await CriarProduto(db);
        await new EstoqueService(db).EntradaAsync(id, new MovimentacaoRequest(1, null, null));

        var r = await new ProdutoService(db).DesativarAsync(id);

        Assert.Equal(TipoErro.Conflito, r.Erro!.Tipo);
    }
}

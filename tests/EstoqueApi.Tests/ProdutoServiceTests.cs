using EstoqueApi.Services;
using Xunit;

namespace EstoqueApi.Tests;

public class ProdutoValidacaoTests
{
    private static ProdutoRequest Valido() => new("ABC-1", "Produto", null, "Geral", 10m, 15m, 1);

    [Fact]
    public void Produto_valido_nao_tem_erro() => Assert.Null(ProdutoService.Validar(Valido()));

    [Fact]
    public void Sku_obrigatorio() => Assert.NotNull(ProdutoService.Validar(Valido() with { Sku = " " }));

    [Fact]
    public void Preco_de_venda_menor_que_custo_e_invalido() =>
        Assert.Contains("venda", ProdutoService.Validar(Valido() with { PrecoVenda = 5m })!.Mensagem);

    [Fact]
    public void Estoque_minimo_negativo_e_invalido() =>
        Assert.NotNull(ProdutoService.Validar(Valido() with { EstoqueMinimo = -1 }));
}

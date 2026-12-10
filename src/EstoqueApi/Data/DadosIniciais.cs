using EstoqueApi.Domain;

namespace EstoqueApi.Data;

/// <summary>Popula o banco com alguns produtos de exemplo na primeira execução.</summary>
public static class DadosIniciais
{
    public static void Popular(AppDbContext db)
    {
        if (db.Produtos.Any()) return;

        var produtos = new[]
        {
            new Produto { Sku = "TEC-001", Nome = "Teclado mecânico ABNT2", Categoria = "Periféricos", PrecoCusto = 180m, PrecoVenda = 299.90m, EstoqueMinimo = 5 },
            new Produto { Sku = "MOU-001", Nome = "Mouse sem fio", Categoria = "Periféricos", PrecoCusto = 45m, PrecoVenda = 89.90m, EstoqueMinimo = 10 },
            new Produto { Sku = "MON-024", Nome = "Monitor 24\" Full HD", Categoria = "Monitores", PrecoCusto = 650m, PrecoVenda = 999.00m, EstoqueMinimo = 3 },
            new Produto { Sku = "SSD-480", Nome = "SSD 480 GB SATA", Categoria = "Armazenamento", PrecoCusto = 160m, PrecoVenda = 249.90m, EstoqueMinimo = 8 },
        };
        db.Produtos.AddRange(produtos);
        db.SaveChanges();

        int[] saldos = { 12, 4, 6, 20 };
        for (int i = 0; i < produtos.Length; i++)
        {
            produtos[i].EstoqueAtual = saldos[i];
            db.Movimentacoes.Add(new Movimentacao
            {
                ProdutoId = produtos[i].Id,
                Tipo = TipoMovimentacao.Entrada,
                Quantidade = saldos[i],
                SaldoAnterior = 0,
                SaldoPosterior = saldos[i],
                CustoUnitario = produtos[i].PrecoCusto,
                Observacao = "Estoque inicial",
            });
        }
        db.SaveChanges();
    }
}

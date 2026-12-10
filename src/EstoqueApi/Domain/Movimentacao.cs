namespace EstoqueApi.Domain;

public enum TipoMovimentacao
{
    Entrada = 1,
    Saida = 2,
    /// <summary>Correção de inventário: define o saldo para um valor contado fisicamente.</summary>
    Ajuste = 3,
}

public class Movimentacao
{
    public int Id { get; set; }
    public int ProdutoId { get; set; }
    public Produto? Produto { get; set; }

    public TipoMovimentacao Tipo { get; set; }

    /// <summary>Quantidade movimentada (sempre positiva; no ajuste é a diferença aplicada, com sinal).</summary>
    public int Quantidade { get; set; }

    public int SaldoAnterior { get; set; }
    public int SaldoPosterior { get; set; }

    /// <summary>Custo unitário informado na entrada (usado para recalcular o custo médio).</summary>
    public decimal? CustoUnitario { get; set; }

    public string? Observacao { get; set; }
    public DateTime Data { get; set; } = DateTime.UtcNow;
}

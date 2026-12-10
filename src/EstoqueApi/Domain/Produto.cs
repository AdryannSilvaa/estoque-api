namespace EstoqueApi.Domain;

public class Produto
{
    public int Id { get; set; }

    /// <summary>Código único do produto (Stock Keeping Unit).</summary>
    public string Sku { get; set; } = string.Empty;

    public string Nome { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public string Categoria { get; set; } = "Geral";

    public decimal PrecoCusto { get; set; }
    public decimal PrecoVenda { get; set; }

    /// <summary>Saldo atual. Só é alterado por meio de movimentações.</summary>
    public int EstoqueAtual { get; set; }

    /// <summary>Abaixo desse saldo o produto aparece no relatório de reposição.</summary>
    public int EstoqueMinimo { get; set; }

    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
    public DateTime? AtualizadoEm { get; set; }

    public List<Movimentacao> Movimentacoes { get; set; } = new();

    public bool AbaixoDoMinimo => EstoqueAtual <= EstoqueMinimo;
    public decimal MargemPercentual => PrecoCusto == 0 ? 0 : Math.Round((PrecoVenda - PrecoCusto) / PrecoCusto * 100, 2);
}

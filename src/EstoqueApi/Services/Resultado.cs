namespace EstoqueApi.Services;

public enum TipoErro
{
    Validacao,
    NaoEncontrado,
    Conflito,
}

public sealed record Erro(TipoErro Tipo, string Mensagem);

/// <summary>
/// Resultado de uma operação de negócio: sucesso com valor ou erro tipado.
/// Evita usar exceções para fluxos esperados (ex.: estoque insuficiente).
/// </summary>
public sealed class Resultado<T>
{
    public T? Valor { get; }
    public Erro? Erro { get; }
    public bool Sucesso => Erro is null;

    private Resultado(T? valor, Erro? erro)
    {
        Valor = valor;
        Erro = erro;
    }

    public static Resultado<T> Ok(T valor) => new(valor, null);
    public static Resultado<T> Falha(TipoErro tipo, string mensagem) => new(default, new Erro(tipo, mensagem));

    public static implicit operator Resultado<T>(Erro erro) => new(default, erro);
}

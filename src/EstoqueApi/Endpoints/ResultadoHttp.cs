using EstoqueApi.Services;

namespace EstoqueApi.Endpoints;

/// <summary>Converte <see cref="Resultado{T}"/> em respostas HTTP padronizadas (RFC 7807 - Problem Details).</summary>
public static class ResultadoHttp
{
    public static IResult ParaHttp<T>(this Resultado<T> resultado, Func<T, IResult> sucesso)
    {
        if (resultado.Sucesso) return sucesso(resultado.Valor!);

        Erro erro = resultado.Erro!;
        int status = erro.Tipo switch
        {
            TipoErro.NaoEncontrado => StatusCodes.Status404NotFound,
            TipoErro.Conflito => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        string titulo = erro.Tipo switch
        {
            TipoErro.NaoEncontrado => "Recurso não encontrado",
            TipoErro.Conflito => "Conflito com o estado atual",
            _ => "Requisição inválida",
        };
        return Results.Problem(detail: erro.Mensagem, statusCode: status, title: titulo);
    }
}

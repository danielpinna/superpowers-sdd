using Microsoft.AspNetCore.Diagnostics;

namespace SolicitacoesVenda.Api.Endpoints;

/// <summary>
/// Um corpo que nem chega a ser desserializado (JSON truncado, tipo trocado,
/// numero fora da faixa) vira <see cref="BadHttpRequestException"/> na ligacao
/// do parametro. Sem este tratador o cliente recebe o nome da excecao e, em
/// desenvolvimento, a pilha inteira. Aqui ele recebe o mesmo 400 em
/// <c>application/problem+json</c> das demais recusas, em qualquer ambiente.
/// </summary>
internal sealed class CorpoInvalidoExceptionHandler : IExceptionHandler
{
    internal const string Titulo = "Solicitação inválida";

    internal const string Detalhe =
        "Não foi possível ler o corpo da requisição. Verifique se o JSON está bem " +
        "formado e se os valores têm o tipo esperado.";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException)
        {
            return false;
        }

        await Results
            .Problem(
                title: Titulo,
                detail: Detalhe,
                statusCode: StatusCodes.Status400BadRequest)
            .ExecuteAsync(httpContext);

        return true;
    }
}

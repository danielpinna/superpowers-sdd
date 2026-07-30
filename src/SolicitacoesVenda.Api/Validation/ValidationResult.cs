namespace SolicitacoesVenda.Api.Validation;

/// <summary>
/// Acumula violacoes por campo. O formato de saida alimenta diretamente
/// o ValidationProblemDetails do ASP.NET.
/// </summary>
public sealed class ValidationResult
{
    private readonly Dictionary<string, List<string>> _erros = new(StringComparer.Ordinal);

    public bool IsValid => _erros.Count == 0;

    public void Adicionar(string campo, string mensagem)
    {
        if (!_erros.TryGetValue(campo, out var mensagens))
        {
            mensagens = [];
            _erros[campo] = mensagens;
        }

        mensagens.Add(mensagem);
    }

    public IDictionary<string, string[]> ToDictionary() =>
        _erros.ToDictionary(
            par => par.Key,
            par => par.Value.ToArray(),
            StringComparer.Ordinal);
}

namespace SolicitacoesVenda.Tests.Integration;

/// <summary>
/// Relogio fixo, para que os testes nao dependam do relogio real nem quebrem
/// a meia-noite.
/// </summary>
internal sealed class FixedTimeProvider(DateTimeOffset agora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => agora;
}

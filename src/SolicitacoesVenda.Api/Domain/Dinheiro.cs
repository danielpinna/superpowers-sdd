namespace SolicitacoesVenda.Api.Domain;

/// <summary>
/// Unica fonte de arredondamento monetario. Validador e endpoint chamam este
/// metodo para que o valor comparado e o valor armazenado nao possam divergir.
/// </summary>
public static class Dinheiro
{
    public static decimal Arredondar(decimal valor) =>
        Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}

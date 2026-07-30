namespace SolicitacoesVenda.Api.Domain;

/// <summary>
/// Calendario puro: reconhece dia util e avanca dias uteis. Dia util e segunda a
/// sexta — feriado conta como dia util, simplificacao deliberada registrada na
/// spec. Nao conhece regra de negocio nem relogio.
/// </summary>
public static class DiasUteis
{
    public static bool EhDiaUtil(DateOnly data) =>
        data.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    /// <summary>
    /// Avanca <paramref name="quantidade"/> dias uteis a partir de
    /// <paramref name="inicio"/>, sem contar o proprio <paramref name="inicio"/>.
    /// Comecando numa quarta e avancando 5, devolve a quarta seguinte.
    /// Quantidade zero devolve <paramref name="inicio"/> inalterado, mesmo que
    /// caia em fim de semana.
    /// Lanca <see cref="ArgumentOutOfRangeException"/> para quantidade negativa e
    /// perto de <see cref="DateOnly.MaxValue"/>, onde o avanco estoura o calendario.
    /// </summary>
    public static DateOnly Adicionar(DateOnly inicio, int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantidade);

        var data = inicio;
        var restantes = quantidade;

        while (restantes > 0)
        {
            data = data.AddDays(1);

            if (EhDiaUtil(data))
            {
                restantes--;
            }
        }

        return data;
    }
}

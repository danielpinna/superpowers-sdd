using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SolicitacoesVenda.Tests.Integration;

/// <summary>
/// A API vera 2026-07-29 como "hoje" durante os testes, salvo quando o instante
/// e informado explicitamente.
/// </summary>
internal sealed class ApiFactory(DateTimeOffset? agora = null) : WebApplicationFactory<Program>
{
    private readonly DateTimeOffset _agora =
        agora ?? new DateTimeOffset(2026, 7, 29, 12, 0, 0, TimeSpan.Zero);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(_agora));
        });
    }
}

using SolicitacoesVenda.Api.Endpoints;
using SolicitacoesVenda.Api.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CorpoInvalidoExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ISolicitacaoVendaRepository, InMemorySolicitacaoVendaRepository>();

var app = builder.Build();

// Antes do roteamento e em todos os ambientes: nenhum corpo hostil pode virar
// 500 nem devolver detalhes de excecao.
app.UseExceptionHandler();

app.MapSolicitacoesVenda();

app.Run();

public partial class Program;

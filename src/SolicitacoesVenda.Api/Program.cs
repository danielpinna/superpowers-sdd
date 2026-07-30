using SolicitacoesVenda.Api.Endpoints;
using SolicitacoesVenda.Api.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ISolicitacaoVendaRepository, InMemorySolicitacaoVendaRepository>();

var app = builder.Build();

app.MapSolicitacoesVenda();

app.Run();

public partial class Program;

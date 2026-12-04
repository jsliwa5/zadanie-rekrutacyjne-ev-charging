using EvCharging.Modules.EnergyMix;
using EvCharging.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSharedInfrastructure(builder.Configuration);
builder.Services.AddEnergyMixModule(builder.Configuration);

var app = builder.Build();

app.UseSharedInfrastructure();
app.MapEnergyMixEndpoints();

app.Run();

public partial class Program;

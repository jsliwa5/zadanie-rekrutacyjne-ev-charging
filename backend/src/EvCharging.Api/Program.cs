using EvCharging.Modules.EnergyMix;
using EvCharging.Modules.Reservations;
using EvCharging.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSharedInfrastructure(builder.Configuration);
builder.Services.AddEnergyMixModule(builder.Configuration);
builder.Services.AddReservationsModule();

var app = builder.Build();

app.UseSharedInfrastructure();
app.MapEnergyMixEndpoints();
app.MapReservationsEndpoints();

app.Run();

public partial class Program;

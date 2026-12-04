using EvCharging.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSharedInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseSharedInfrastructure();

app.Run();

public partial class Program;

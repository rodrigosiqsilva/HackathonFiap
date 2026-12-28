using ConexaoSolidaria.Worker.Data;
using ConexaoSolidaria.Worker.Workers;
using Microsoft.EntityFrameworkCore;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

var postgresConnection = builder.Configuration.GetConnectionString("Postgres")
    ?? "Host=localhost;Port=5432;Database=conexao_solidaria;Username=postgres;Password=postgres";

builder.Services.AddDbContext<WorkerDbContext>(options =>
    options.UseNpgsql(postgresConnection));

builder.Services.AddHostedService<DoacaoConsumerWorker>();

var app = builder.Build();

app.UseHttpMetrics();
app.MapMetrics("/metrics");
app.MapGet("/health", async (WorkerDbContext db) =>
{
    var dbOk = await db.Database.CanConnectAsync();
    return dbOk
        ? Results.Ok(new { status = "Healthy", service = "ConexaoSolidaria.Worker", database = "Connected", timestamp = DateTime.UtcNow })
        : Results.Json(new { status = "Unhealthy", service = "ConexaoSolidaria.Worker", database = "Disconnected" }, statusCode: 503);
});

app.Run();

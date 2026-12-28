using System.Text;
using System.Text.Json.Serialization;
using ConexaoSolidaria.Api.Data;
using ConexaoSolidaria.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Conexão Solidária API — ONG Esperança Solidária",
        Version = "v1",
        Description = "MVP da plataforma Conexão Solidária (FIAP PosTech 11NETT Hackathon)."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Informe o token JWT obtido no endpoint /api/auth/login"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var postgresConnection = builder.Configuration.GetConnectionString("Postgres")
    ?? "Host=localhost;Port=5432;Database=conexao_solidaria;Username=postgres;Password=postgres";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(postgresConnection));

builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();
builder.Services.AddSingleton<DoacaoHistoricoService>();

var jwtSecret = builder.Configuration["Jwt:Secret"] ?? "ConexaoSolidariaSuperSecretKeyHackathonFIAP2026!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "ConexaoSolidaria.Api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "ConexaoSolidaria.Clients";

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Inicialização e seed do banco PostgreSQL com retry para aguardar container subir
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    for (int tentativa = 1; tentativa <= 10; tentativa++)
    {
        try
        {
            await AppDbContext.SeedAsync(db, logger);
            break;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Aguardando PostgreSQL ficar disponível (tentativa {Tentativa}/10)...", tentativa);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }
}

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Conexão Solidária API v1");
    c.RoutePrefix = "swagger";
});

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseHttpMetrics();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapMetrics("/metrics");
app.MapGet("/health", async (AppDbContext db) =>
{
    var dbOk = await db.Database.CanConnectAsync();
    return dbOk
        ? Results.Ok(new { status = "Healthy", service = "ConexaoSolidaria.Api", database = "Connected", timestamp = DateTime.UtcNow })
        : Results.Json(new { status = "Unhealthy", service = "ConexaoSolidaria.Api", database = "Disconnected" }, statusCode: 503);
});

app.Run();

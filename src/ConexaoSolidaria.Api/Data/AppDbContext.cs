using ConexaoSolidaria.Domain.Entities;
using ConexaoSolidaria.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Campanha> Campanhas => Set<Campanha>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("usuarios");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.NomeCompleto).IsRequired().HasMaxLength(200);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(200);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Cpf).IsRequired().HasMaxLength(11);
            entity.Property(u => u.SenhaHash).IsRequired().HasMaxLength(200);
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(30);
            entity.Property(u => u.CriadoEm).IsRequired();
        });

        modelBuilder.Entity<Campanha>(entity =>
        {
            entity.ToTable("campanhas");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Titulo).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Descricao).IsRequired().HasMaxLength(2000);
            entity.Property(c => c.DataInicio).IsRequired();
            entity.Property(c => c.DataFim).IsRequired();
            entity.Property(c => c.MetaFinanceira).HasColumnType("numeric(18,2)").IsRequired();
            entity.Property(c => c.ValorTotalArrecadado).HasColumnType("numeric(18,2)").IsRequired();
            entity.Property(c => c.Status).HasConversion<string>().HasMaxLength(30);
            entity.Property(c => c.CriadoEm).IsRequired();
            entity.Property(c => c.AtualizadoEm).IsRequired();
        });
    }

    public static async Task SeedAsync(AppDbContext db, ILogger logger)
    {
        await db.Database.EnsureCreatedAsync();

        if (!await db.Usuarios.AnyAsync(u => u.Email == "gestor@esperancasolidaria.org"))
        {
            var gestor = new Usuario(
                "Gestor Esperança Solidária",
                "gestor@esperancasolidaria.org",
                "52998224725",
                BCrypt.Net.BCrypt.HashPassword("Gestor@123"),
                UserRole.GestorONG);

            db.Usuarios.Add(gestor);
            logger.LogInformation("Usuário GestorONG padrão criado: gestor@esperancasolidaria.org / Gestor@123");
        }

        if (!await db.Usuarios.AnyAsync(u => u.Email == "doador@esperancasolidaria.org"))
        {
            var doador = new Usuario(
                "Maria Doadora",
                "doador@esperancasolidaria.org",
                "11144477735",
                BCrypt.Net.BCrypt.HashPassword("Doador@123"),
                UserRole.Doador);

            db.Usuarios.Add(doador);
            logger.LogInformation("Usuário Doador de demonstração criado: doador@esperancasolidaria.org / Doador@123");
        }

        if (!await db.Campanhas.AnyAsync())
        {
            var agora = DateTime.UtcNow;
            db.Campanhas.AddRange(
                new Campanha(
                    "Material Escolar 2027",
                    "Arrecadação para compra de mochilas, cadernos e kits escolares para 200 crianças atendidas pela ONG.",
                    agora,
                    agora.AddMonths(3),
                    15000m,
                    StatusCampanha.Ativa,
                    agora),
                new Campanha(
                    "Cestas Básicas Esperança",
                    "Garantia de alimentação mensal para famílias em situação de vulnerabilidade na comunidade.",
                    agora,
                    agora.AddMonths(6),
                    30000m,
                    StatusCampanha.Ativa,
                    agora));
            logger.LogInformation("Campanhas iniciais de demonstração criadas.");
        }

        await db.SaveChangesAsync();
    }
}

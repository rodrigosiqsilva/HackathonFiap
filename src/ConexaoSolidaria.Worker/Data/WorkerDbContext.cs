using ConexaoSolidaria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Worker.Data;

public class WorkerDbContext : DbContext
{
    public WorkerDbContext(DbContextOptions<WorkerDbContext> options) : base(options) { }

    public DbSet<Campanha> Campanhas => Set<Campanha>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
}

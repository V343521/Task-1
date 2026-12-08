using LogicSimulator.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace LogicSimulator.Data;

/// <summary>
/// EF Core-контекст хранения схем. SQLite-файл создаётся автоматически.
/// </summary>
public sealed class CircuitDbContext : DbContext
{
    public CircuitDbContext(DbContextOptions<CircuitDbContext> options)
        : base(options)
    {
    }

    public DbSet<CircuitRecord> Circuits => Set<CircuitRecord>();

    public DbSet<ElementRecord> Elements => Set<ElementRecord>();

    public DbSet<ConnectionRecord> Connections => Set<ConnectionRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CircuitRecord>(entity =>
        {
            entity.ToTable("Circuits");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.HasIndex(e => e.Name).IsUnique();

            entity.HasMany(e => e.Elements)
                .WithOne()
                .HasForeignKey(e => e.CircuitId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Connections)
                .WithOne()
                .HasForeignKey(e => e.CircuitId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ElementRecord>(entity =>
        {
            entity.ToTable("Elements");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(e => new { e.CircuitId, e.ElementId }).IsUnique();
        });

        modelBuilder.Entity<ConnectionRecord>(entity =>
        {
            entity.ToTable("Connections");
            entity.HasKey(e => e.Id);
        });
    }
}

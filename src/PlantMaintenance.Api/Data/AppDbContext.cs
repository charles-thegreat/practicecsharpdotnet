using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PlantMaintenance.Api.Domain;

namespace PlantMaintenance.Api.Data;

// Services depend on AppDbContext. The provider-specific subclasses (SqlServerDbContext,
// SqliteDbContext) exist so each database gets its own set of migrations.
public abstract class AppDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // All timestamps are stored as UTC and come back marked as UTC.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Equipment>(e =>
        {
            e.Property(x => x.AssetTag).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Line).HasMaxLength(50);
            e.Property(x => x.Type).HasMaxLength(50);
            e.HasIndex(x => x.AssetTag).IsUnique();
        });

        modelBuilder.Entity<Technician>(t =>
        {
            t.Property(x => x.Name).HasMaxLength(100);
            t.Property(x => x.Specialty).HasConversion<string>().HasMaxLength(20);
            t.Property(x => x.Shift).HasConversion<string>().HasMaxLength(10);
        });

        modelBuilder.Entity<WorkOrder>(w =>
        {
            w.Property(x => x.Title).HasMaxLength(200);
            w.Property(x => x.Description).HasMaxLength(2000);
            w.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            w.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

            w.HasOne(x => x.Equipment)
                .WithMany(e => e.WorkOrders)
                .HasForeignKey(x => x.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict);

            w.HasOne(x => x.Technician)
                .WithMany(t => t.WorkOrders)
                .HasForeignKey(x => x.TechnicianId)
                .OnDelete(DeleteBehavior.SetNull);

            w.HasIndex(x => x.Status);
            w.HasIndex(x => x.ReportedAt);
            w.HasIndex(x => x.DueDate);
        });
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}

public class SqlServerDbContext(DbContextOptions<SqlServerDbContext> options) : AppDbContext(options);

public class SqliteDbContext(DbContextOptions<SqliteDbContext> options) : AppDbContext(options);

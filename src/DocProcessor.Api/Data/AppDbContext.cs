using Microsoft.EntityFrameworkCore;

namespace DocProcessor.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ProcessEntity> Processes => Set<ProcessEntity>();
    public DbSet<ProcessResultEntity> ProcessResults => Set<ProcessResultEntity>();
    public DbSet<ActivityLogEntity> ActivityLogs => Set<ActivityLogEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProcessEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status)
                  .HasConversion<string>()
                  .HasMaxLength(20);
            entity.Property(e => e.FolderPath).HasMaxLength(1000);
            entity.Property(e => e.ErrorMessage).HasMaxLength(2000);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.CreatedAt);
        });

        modelBuilder.Entity<ProcessResultEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Process)
                  .WithOne(p => p.Result)
                  .HasForeignKey<ProcessResultEntity>(e => e.ProcessId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => e.ProcessId).IsUnique();
        });

        modelBuilder.Entity<ActivityLogEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Level).HasMaxLength(20);
            entity.Property(e => e.Message).HasMaxLength(2000);
            entity.HasOne(e => e.Process)
                  .WithMany(p => p.ActivityLogs)
                  .HasForeignKey(e => e.ProcessId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => e.ProcessId);
            entity.HasIndex(e => e.Timestamp);
        });
    }
}

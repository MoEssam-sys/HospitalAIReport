using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Common;
using HospitalAIReport.Data.Entities.Core;
using HospitalAIReport.Data.Entities.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HospitalAIReport.Data;

public sealed class HospitalAIReportDbContext(
    DbContextOptions<HospitalAIReportDbContext> options)
    : DbContext(options)
{
    public DbSet<DataSource> DataSources => Set<DataSource>();

    public DbSet<SystemSetting> Settings => Set<SystemSetting>();

    public DbSet<ErrorDefinition> ErrorDefinitions => Set<ErrorDefinition>();

    public DbSet<ErrorEvent> ErrorEvents => Set<ErrorEvent>();

    public DbSet<ReportExecutionLog> ReportExecutionLogs => Set<ReportExecutionLog>();

    public DbSet<Domain> Domains => Set<Domain>();

    public DbSet<DatabaseTable> DatabaseTables => Set<DatabaseTable>();

    public DbSet<DatabaseColumn> DatabaseColumns => Set<DatabaseColumn>();

    public DbSet<DatabaseKey> DatabaseKeys => Set<DatabaseKey>();

    public DbSet<DatabaseKeyColumn> DatabaseKeyColumns => Set<DatabaseKeyColumn>();

    public DbSet<DatabaseRelationship> DatabaseRelationships =>
        Set<DatabaseRelationship>();

    public DbSet<RelationshipColumn> RelationshipColumns =>
        Set<RelationshipColumn>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(HospitalAIReportDbContext).Assembly);
    }

    public override int SaveChanges()
    {
        ApplyAuditValues(ChangeTracker);
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        ApplyAuditValues(ChangeTracker);
        return base.SaveChangesAsync(cancellationToken);
    }

    private static void ApplyAuditValues(ChangeTracker changeTracker)
    {
        var now = DateTime.UtcNow;

        foreach (EntityEntry<BaseEntity> entry in
                 changeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Property(entity => entity.CreatedAt).IsModified = false;
            }
        }
    }
}

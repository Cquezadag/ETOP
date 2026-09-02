using ETOP.Domain.Scheduling.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ETOP.Infrastructure.Persistence.Configurations;

public class ScheduledCallConfiguration : IEntityTypeConfiguration<ScheduledCall>
{
    public void Configure(EntityTypeBuilder<ScheduledCall> builder)
    {
        builder.ToTable("ScheduledCalls", "scheduling");

        builder.HasKey(e => e.Id);
        builder.Ignore(e => e.DomainEvents);
        builder.Ignore(e => e.UpdatedAt);

        builder.HasIndex(e => e.TenantId).HasDatabaseName("idx_scheduledcalls_tenant");
        builder.HasIndex(e => new { e.TenantId, e.IsEnabled }).HasDatabaseName("idx_scheduledcalls_tenant_enabled");
        builder.HasIndex(e => new { e.IsEnabled, e.NextCallAt }).HasDatabaseName("idx_scheduledcalls_enabled");

        builder.Property(e => e.CreatedBy).HasMaxLength(200);
    }
}

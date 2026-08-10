using ETOP.Domain.Scheduling.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations;

public class ScheduledCallExecutionConfiguration : IEntityTypeConfiguration<ScheduledCallExecution>
{
    public void Configure(EntityTypeBuilder<ScheduledCallExecution> builder)
    {
        builder.ToTable("ScheduledCallExecutions", "scheduling");

        builder.HasKey(e => e.Id);
        builder.Ignore(e => e.UpdatedAt);

        builder.Property(e => e.Status).HasMaxLength(20).IsRequired();
        builder.Property(e => e.PhoneNumber).HasMaxLength(50).IsRequired();
        builder.Property(e => e.AsteriskChannel).HasMaxLength(200);
        builder.Property(e => e.ErrorCode).HasMaxLength(50);

        builder.HasIndex(e => e.ScheduledCallId).HasDatabaseName("idx_executions_schedule");
        builder.HasIndex(e => e.DeviceId).HasDatabaseName("idx_executions_device");
        builder.HasIndex(e => new { e.Status, e.ScheduledAt }).HasDatabaseName("idx_executions_status");
    }
}

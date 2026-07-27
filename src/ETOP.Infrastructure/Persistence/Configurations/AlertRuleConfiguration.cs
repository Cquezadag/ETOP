using ETOP.Domain.AlertRules.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations;

public class AlertRuleConfiguration : IEntityTypeConfiguration<AlertRule>
{
    public void Configure(EntityTypeBuilder<AlertRule> builder)
    {
        builder.ToTable("AlertRules", "rules");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId);

        builder.Property(r => r.RuleId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(r => r.Description)
            .HasMaxLength(2000);

        builder.Property(r => r.StreamName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.MetricName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.Operator)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(r => r.Threshold)
            .IsRequired();

        builder.Property(r => r.Severity)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(r => r.DeviceType)
            .HasMaxLength(100);

        builder.Property(r => r.IsActive)
            .IsRequired();

        builder.Property(r => r.IsDefault)
            .IsRequired();

        builder.Ignore(r => r.DomainEvents);

        builder.HasIndex(r => r.TenantId);
        builder.HasIndex(r => r.RuleId);
        builder.HasIndex(r => new { r.TenantId, r.RuleId });
        builder.HasIndex(r => new { r.IsDefault, r.IsActive });
    }
}

using ETOP.Domain.NotificationPreferences.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations;

public class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.ToTable("NotificationPreferences", "notifications");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.TenantId)
            .IsRequired();

        builder.Property(n => n.RuleId)
            .HasMaxLength(100);

        builder.Property(n => n.Channel)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(n => n.Recipient)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(n => n.IsEnabled)
            .IsRequired();

        builder.Property(n => n.SeverityFilter)
            .HasMaxLength(200);

        builder.Ignore(n => n.DomainEvents);

        builder.HasIndex(n => n.TenantId);
        builder.HasIndex(n => new { n.TenantId, n.RuleId });
        builder.HasIndex(n => new { n.TenantId, n.IsEnabled });
    }
}

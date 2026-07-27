using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations;

public class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.ToTable("Incidents", "ops");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.TenantId)
            .IsRequired();

        builder.Property(i => i.DeviceId)
            .IsRequired();

        builder.Property(i => i.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(i => i.Description)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(i => i.Severity)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(i => i.Status)
            .IsRequired();

        builder.Property(i => i.RuleId)
            .HasMaxLength(100);

        builder.Property(i => i.Resolution)
            .HasMaxLength(2000);

        builder.HasIndex(i => i.TenantId);
        builder.HasIndex(i => i.DeviceId);
        builder.HasIndex(i => i.Status);
        builder.HasIndex(i => i.CreatedAt);
        builder.HasIndex(i => new { i.TenantId, i.Status, i.CreatedAt });
    }
}

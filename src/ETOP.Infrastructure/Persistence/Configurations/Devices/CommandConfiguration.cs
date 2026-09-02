using ETOP.Domain.Devices.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations.Devices;

public class CommandConfiguration : IEntityTypeConfiguration<Command>
{
    public void Configure(EntityTypeBuilder<Command> builder)
    {
        builder.ToTable("Commands", "devices");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId)
            .IsRequired();

        builder.Property(c => c.CommandType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.DeviceId)
            .IsRequired();

        builder.Property(c => c.Status)
            .IsRequired();

        builder.Property(c => c.SentAt)
            .IsRequired();

        builder.Property(c => c.StartedAt);

        builder.Property(c => c.CompletedAt);

        builder.Property(c => c.ResultOutput)
            .HasMaxLength(4000);

        builder.Property(c => c.ErrorMessage)
            .HasMaxLength(2000);

        builder.Property(c => c.ErrorCode)
            .HasMaxLength(100);

        builder.Property(c => c.CallerInfo)
            .HasMaxLength(200);

        builder.Ignore(c => c.Parameters);

        builder.HasIndex(c => c.TenantId);
        builder.HasIndex(c => new { c.TenantId, c.DeviceId });
    }
}

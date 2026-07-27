using ETOP.Domain.Devices.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations.Devices;

public class TelemetryStreamConfiguration : IEntityTypeConfiguration<TelemetryStream>
{
    public void Configure(EntityTypeBuilder<TelemetryStream> builder)
    {
        builder.ToTable("TelemetryStreams", "devices");

        builder.HasKey(ts => ts.Id);

        builder.Property(ts => ts.DeviceId)
            .IsRequired();

        builder.Property(ts => ts.StreamName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(ts => ts.MetricName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(ts => ts.Unit)
            .HasMaxLength(50);

        builder.Property(ts => ts.Value)
            .IsRequired();

        builder.Property(ts => ts.Timestamp)
            .IsRequired();

        builder.Property(ts => ts.ValidationStatus)
            .IsRequired();

        builder.Property(ts => ts.ValidationErrors)
            .HasMaxLength(500);
    }
}

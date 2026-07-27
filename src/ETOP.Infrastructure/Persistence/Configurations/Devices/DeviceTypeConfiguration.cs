using ETOP.Domain.Devices.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations.Devices;

public class DeviceTypeConfiguration : IEntityTypeConfiguration<DeviceType>
{
    public void Configure(EntityTypeBuilder<DeviceType> builder)
    {
        builder.ToTable("DeviceTypes", "devices");

        builder.HasKey(dt => dt.Id);

        builder.Property(dt => dt.DeviceTypeId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(dt => dt.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(dt => dt.Manufacturer)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(dt => dt.Description)
            .HasMaxLength(1000);

        builder.Ignore(dt => dt.SupportedCommands);
        builder.Ignore(dt => dt.TelemetryStreams);
    }
}

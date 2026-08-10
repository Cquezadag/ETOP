using ETOP.Domain.Devices.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations.Devices;

public class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("Devices", "devices");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.TenantId)
            .IsRequired();

        builder.Property(d => d.DeviceName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(d => d.SerialNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(d => d.Model)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(d => d.FirmwareVersion)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(d => d.Manufacturer)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(d => d.Status)
            .IsRequired();

        builder.Property(d => d.DeviceTypeId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(d => d.AdapterId)
            .HasMaxLength(100);

        builder.Property(d => d.Description)
            .HasMaxLength(2000)
            .HasDefaultValue("");

        builder.Property(d => d.LocationName)
            .HasMaxLength(500)
            .HasDefaultValue("");

        builder.Property(d => d.LastSeenAt);
        builder.Property(d => d.LastCommandAt);
        builder.Property(d => d.LastTelemetryAt);

        // Device identity fields (auto-detected via AT commands)
        builder.Property(d => d.PhoneImei).HasMaxLength(20);
        builder.Property(d => d.PhoneImsi).HasMaxLength(20);
        builder.Property(d => d.NetworkOperator).HasMaxLength(50);
        builder.Property(d => d.DeviceModel).HasMaxLength(100);
        builder.Property(d => d.DeviceManufacturer).HasMaxLength(100);

        builder.Ignore(d => d.DomainEvents);
        builder.Ignore(d => d.ConnectedAdapters);
        builder.Ignore(d => d.Capabilities);
        builder.Ignore(d => d.Configuration);
        builder.Ignore(d => d.Location);

        builder.HasIndex(d => d.TenantId);
        builder.HasIndex(d => new { d.TenantId, d.Status });
    }
}

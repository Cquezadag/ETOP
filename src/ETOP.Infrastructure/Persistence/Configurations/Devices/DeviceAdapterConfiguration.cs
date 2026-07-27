using ETOP.Domain.Devices.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations.Devices;

public class DeviceAdapterConfiguration : IEntityTypeConfiguration<DeviceAdapter>
{
    public void Configure(EntityTypeBuilder<DeviceAdapter> builder)
    {
        builder.ToTable("DeviceAdapters", "devices");

        builder.HasKey(da => da.Id);

        builder.Property(da => da.AdapterId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(da => da.DisplayName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(da => da.Version)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(da => da.Manufacturer)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(da => da.Status)
            .IsRequired();

        builder.Ignore(da => da.SupportedDeviceTypes);
        builder.Ignore(da => da.LastHealthCheckAt);
        builder.Ignore(da => da.Capabilities);
        builder.Ignore(da => da.Configuration);
        builder.Ignore(da => da.Health);
    }
}

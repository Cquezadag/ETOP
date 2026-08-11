using ETOP.Domain.Devices.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations;

public class PollingConfigConfiguration : IEntityTypeConfiguration<PollingConfig>
{
    public void Configure(EntityTypeBuilder<PollingConfig> builder)
    {
        builder.ToTable("PollingConfig", "devices");

        builder.HasKey(e => e.Id);

        builder.HasIndex(e => e.TenantId).HasDatabaseName("idx_pollingconfig_tenant");
    }
}

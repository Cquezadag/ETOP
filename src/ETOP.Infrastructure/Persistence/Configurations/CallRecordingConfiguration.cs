using ETOP.Domain.Recordings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETOP.Infrastructure.Persistence.Configurations;

public class CallRecordingConfiguration : IEntityTypeConfiguration<CallRecording>
{
    public void Configure(EntityTypeBuilder<CallRecording> builder)
    {
        builder.ToTable("CallRecordings", "recordings");
        builder.Property(e => e.PhoneNumber).HasMaxLength(50);
        builder.Property(e => e.Direction).HasMaxLength(20);
        builder.Property(e => e.Status).HasMaxLength(20);
        builder.Property(e => e.AsteriskChannel).HasMaxLength(200);
        builder.Property(e => e.AsteriskUniqueId).HasMaxLength(100);
        builder.Property(e => e.RecordingPath).HasMaxLength(500);
        builder.Property(e => e.Format).HasMaxLength(10);
        builder.Property(e => e.Notes).HasMaxLength(500);
        builder.Property(e => e.CallerInfo).HasMaxLength(200);
        builder.HasIndex(e => new { e.TenantId, e.DeviceId });
        builder.HasIndex(e => e.AsteriskUniqueId);
    }
}

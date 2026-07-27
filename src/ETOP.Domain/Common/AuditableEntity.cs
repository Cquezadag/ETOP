namespace ETOP.Domain.Common;

public abstract class AuditableEntity : Entity
{
    public string? CreatedBy { get; set; }
    public new DateTime CreatedAt { get; set; }
    public string? LastModifiedBy { get; set; }
    public DateTime? LastModifiedAt { get; set; }
}

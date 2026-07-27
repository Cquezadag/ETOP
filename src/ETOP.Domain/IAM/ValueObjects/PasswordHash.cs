using ETOP.Domain.Common;

namespace ETOP.Domain.IAM.ValueObjects;

public class PasswordHash : ValueObject
{
    public string Hash { get; }

    private PasswordHash(string hash)
    {
        Hash = hash;
    }

    public static PasswordHash Create(string hash)
    {
        Guard.NotNullOrEmpty(hash, nameof(hash));
        return new PasswordHash(hash);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Hash;
    }

    public override string ToString() => "[REDACTED]";
}

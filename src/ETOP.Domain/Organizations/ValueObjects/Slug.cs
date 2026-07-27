using System.Text.RegularExpressions;
using ETOP.Domain.Common;

namespace ETOP.Domain.Organizations.ValueObjects;

public class Slug : ValueObject
{
    private static readonly Regex SlugRegex = new(
        @"^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.Compiled);

    public string Value { get; }

    private Slug(string value)
    {
        Value = value;
    }

    public static Slug Create(string slug)
    {
        Guard.NotNullOrEmpty(slug, nameof(slug));
        slug = slug.Trim().ToLowerInvariant();

        if (!SlugRegex.IsMatch(slug))
            throw new ArgumentException($"Invalid slug format: {slug}", nameof(slug));

        return new Slug(slug);
    }

    public static Slug FromName(string name)
    {
        Guard.NotNullOrEmpty(name, nameof(name));
        var slug = name.Trim().ToLowerInvariant()
            .Replace(" ", "-")
            .Replace("_", "-");
        slug = Regex.Replace(slug, @"[^a-z0-9-]", "");
        slug = Regex.Replace(slug, @"-+", "-");
        slug = slug.Trim('-');

        return Create(slug);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

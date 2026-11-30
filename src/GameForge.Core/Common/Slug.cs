using System.Text.RegularExpressions;

namespace GameForge.Core.Common;

public sealed partial record Slug
{
    private const int MaxLength = 64;

    public Slug(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        if (value.Length > MaxLength || !SlugPattern().IsMatch(value))
        {
            throw new ArgumentException(
                $"'{value}' is not a slug: lowercase letters and digits, segments joined by '-' or '.', at most {MaxLength} characters.",
                nameof(value));
        }

        Value = value;
    }

    public string Value { get; }

    public override string ToString() => Value;

    [GeneratedRegex("^[a-z0-9]+([.-][a-z0-9]+)*$")]
    private static partial Regex SlugPattern();
}

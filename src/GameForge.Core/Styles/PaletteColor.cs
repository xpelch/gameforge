using System.Text.RegularExpressions;

namespace GameForge.Core.Styles;

public sealed partial record PaletteColor
{
    public PaletteColor(string name, string? hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (hex is not null && !HexPattern().IsMatch(hex))
        {
            throw new ArgumentException($"'{hex}' is not a #rrggbb color.", nameof(hex));
        }

        Name = name;
        Hex = hex;
    }

    public string Name { get; }

    public string? Hex { get; }

    [GeneratedRegex("^#[0-9a-f]{6}$")]
    private static partial Regex HexPattern();
}

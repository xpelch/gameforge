using GameForge.Core.Common;

namespace GameForge.Core.Styles;

public readonly record struct StyleProfileVersionId(Guid Value)
{
    public static StyleProfileVersionId New() => new(Guid.CreateVersion7());
}

public sealed class StyleProfileVersion
{
    private StyleProfileVersion(
        StyleProfileVersionId id,
        StyleProfileId styleProfileId,
        int number,
        string originalPrompt,
        Sha256Hash sourceSha256,
        IReadOnlyList<StyleSection> sections,
        IReadOnlyList<PaletteColor> palette,
        DateTimeOffset createdAt)
    {
        Id = id;
        StyleProfileId = styleProfileId;
        Number = number;
        OriginalPrompt = originalPrompt;
        SourceSha256 = sourceSha256;
        Sections = sections;
        Palette = palette;
        CreatedAt = createdAt;
    }

    internal static StyleProfileVersion Publish(
        StyleProfileId styleProfileId,
        int number,
        StyleProfileContent content,
        DateTimeOffset createdAt) =>
        new(
            StyleProfileVersionId.New(),
            styleProfileId,
            number,
            content.OriginalPrompt,
            Sha256Hash.OfText(content.OriginalPrompt),
            content.PermanentSections,
            content.Palette,
            createdAt);

    public StyleProfileVersionId Id { get; private set; }

    public StyleProfileId StyleProfileId { get; private set; }

    public int Number { get; private set; }

    public string OriginalPrompt { get; private set; }

    public Sha256Hash SourceSha256 { get; private set; }

    public IReadOnlyList<StyleSection> Sections { get; private set; }

    public IReadOnlyList<PaletteColor> Palette { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public bool Holds(StyleProfileContent content) =>
        string.Equals(OriginalPrompt, content.OriginalPrompt, StringComparison.Ordinal)
        && Sections.SequenceEqual(content.PermanentSections)
        && Palette.SequenceEqual(content.Palette);

    public bool IsInPalette(string colorName) =>
        Palette.Any(color => string.Equals(color.Name, colorName, StringComparison.OrdinalIgnoreCase));
}

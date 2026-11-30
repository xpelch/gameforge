namespace GameForge.Core.Styles;

public sealed record StyleProfileContent
{
    public StyleProfileContent(
        string originalPrompt,
        IReadOnlyList<StyleSection> permanentSections,
        IReadOnlyList<PaletteColor> palette)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalPrompt);
        RequireDistinctNonEmpty(permanentSections.Select(section => section.Heading), nameof(permanentSections));
        RequireDistinctNonEmpty(palette.Select(color => color.Name), nameof(palette));

        var missing = permanentSections.FirstOrDefault(
            section => !originalPrompt.Contains(section.Text, StringComparison.Ordinal));

        if (missing is not null)
        {
            throw new ArgumentException(
                $"Section '{missing.Heading}' is not verbatim text of the original prompt.",
                nameof(permanentSections));
        }

        OriginalPrompt = originalPrompt;
        PermanentSections = [.. permanentSections];
        Palette = [.. palette];
    }

    public string OriginalPrompt { get; }

    public IReadOnlyList<StyleSection> PermanentSections { get; }

    public IReadOnlyList<PaletteColor> Palette { get; }

    private static void RequireDistinctNonEmpty(IEnumerable<string> names, string parameterName)
    {
        var all = names.ToList();

        if (all.Count == 0)
        {
            throw new ArgumentException("At least one entry is required.", parameterName);
        }

        if (all.Distinct(StringComparer.OrdinalIgnoreCase).Count() != all.Count)
        {
            throw new ArgumentException("Entries must have distinct names.", parameterName);
        }
    }
}

namespace GameForge.Core.Assets;

public sealed record AssetSubject
{
    private const int MinimumDominantColors = 2;
    private const int MaximumDominantColors = 3;

    public AssetSubject(
        string summary,
        IReadOnlyList<string> dominantColors,
        string? personality,
        string? distinctiveFeatures)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(summary);

        var colors = dominantColors.Select(color => color.Trim()).ToList();

        if (colors.Count is < MinimumDominantColors or > MaximumDominantColors
            || colors.Any(string.IsNullOrEmpty)
            || colors.Distinct(StringComparer.OrdinalIgnoreCase).Count() != colors.Count)
        {
            throw new ArgumentException(
                $"An asset has {MinimumDominantColors} to {MaximumDominantColors} distinct dominant colors.",
                nameof(dominantColors));
        }

        Summary = summary.Trim();
        DominantColors = colors;
        Personality = NullIfBlank(personality);
        DistinctiveFeatures = NullIfBlank(distinctiveFeatures);
    }

    public string Summary { get; }

    public IReadOnlyList<string> DominantColors { get; }

    public string? Personality { get; }

    public string? DistinctiveFeatures { get; }

    public string ToPromptText()
    {
        var lines = new List<string>
        {
            $"Subject: {Summary}",
            $"Dominant colors: {string.Join(", ", DominantColors)}",
        };

        if (Personality is not null)
        {
            lines.Add($"Personality: {Personality}");
        }

        if (DistinctiveFeatures is not null)
        {
            lines.Add($"Distinctive features: {DistinctiveFeatures}");
        }

        return string.Join('\n', lines);
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

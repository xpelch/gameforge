namespace GameForge.Core.References;

public static class ConditioningSet
{
    public static IReadOnlyList<ReferenceImage> Select(IEnumerable<ReferenceImage> library)
    {
        var images = library.ToList();

        var approved = images
            .Where(image => image.Kind == ReferenceKind.ApprovedOriginal)
            .OrderBy(image => image.LibraryGeneration)
            .ThenBy(image => image.RelativePath, StringComparer.Ordinal)
            .ToList();

        if (approved.Count > 0)
        {
            return approved;
        }

        return images
            .Where(image => image.Kind == ReferenceKind.HistoricalBootstrap)
            .OrderBy(image => image.RelativePath, StringComparer.Ordinal)
            .ToList();
    }
}

using GameForge.Core.Assets;
using GameForge.Core.Common;
using GameForge.Core.References;
using GameForge.Core.Styles;

namespace GameForge.Core.Recipes;

public readonly record struct GenerationRecipeId(Guid Value)
{
    public static GenerationRecipeId New() => new(Guid.CreateVersion7());
}

public sealed record RecipeDefinition(
    Slug Key,
    int Version,
    AssetCategory AssetCategory,
    Slug StyleProfileKey,
    int StyleProfileVersion,
    int CandidateCount,
    IReadOnlyList<StyleSection> SubjectDefaults,
    IReadOnlyList<StyleSection> ProductionConstraints,
    string FinalRequest);

public sealed class GenerationRecipe
{
    private const int MinimumCandidateCount = 1;
    private const int FirstVersion = 1;
    private const string BlockSeparator = "\n\n";

    private GenerationRecipe(
        GenerationRecipeId id,
        Slug key,
        int version,
        AssetCategory assetCategory,
        Slug styleProfileKey,
        int styleProfileVersion,
        int candidateCount,
        IReadOnlyList<StyleSection> subjectDefaults,
        IReadOnlyList<StyleSection> productionConstraints,
        string finalRequest)
    {
        Id = id;
        Key = key;
        Version = version;
        AssetCategory = assetCategory;
        StyleProfileKey = styleProfileKey;
        StyleProfileVersion = styleProfileVersion;
        CandidateCount = candidateCount;
        SubjectDefaults = subjectDefaults;
        ProductionConstraints = productionConstraints;
        FinalRequest = finalRequest;
    }

    public GenerationRecipeId Id { get; private set; }

    public Slug Key { get; private set; }

    public int Version { get; private set; }

    public AssetCategory AssetCategory { get; private set; }

    public Slug StyleProfileKey { get; private set; }

    public int StyleProfileVersion { get; private set; }

    public int CandidateCount { get; private set; }

    public IReadOnlyList<StyleSection> SubjectDefaults { get; private set; }

    public IReadOnlyList<StyleSection> ProductionConstraints { get; private set; }

    public string FinalRequest { get; private set; }

    public static void Validate(RecipeDefinition definition)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(definition.Version, FirstVersion);
        ArgumentOutOfRangeException.ThrowIfLessThan(definition.StyleProfileVersion, FirstVersion);
        ArgumentOutOfRangeException.ThrowIfLessThan(definition.CandidateCount, MinimumCandidateCount);
        ArgumentException.ThrowIfNullOrWhiteSpace(definition.FinalRequest);
    }

    public static GenerationRecipe Define(RecipeDefinition definition)
    {
        Validate(definition);

        return new GenerationRecipe(
            GenerationRecipeId.New(),
            definition.Key,
            definition.Version,
            definition.AssetCategory,
            definition.StyleProfileKey,
            definition.StyleProfileVersion,
            definition.CandidateCount,
            [.. definition.SubjectDefaults],
            [.. definition.ProductionConstraints],
            definition.FinalRequest.Trim());
    }

    public bool IsDefinedBy(RecipeDefinition definition) =>
        Key == definition.Key
        && Version == definition.Version
        && AssetCategory == definition.AssetCategory
        && StyleProfileKey == definition.StyleProfileKey
        && StyleProfileVersion == definition.StyleProfileVersion
        && CandidateCount == definition.CandidateCount
        && SubjectDefaults.SequenceEqual(definition.SubjectDefaults)
        && ProductionConstraints.SequenceEqual(definition.ProductionConstraints)
        && string.Equals(FinalRequest, definition.FinalRequest.Trim(), StringComparison.Ordinal);

    public PromptComposition Compose(
        StyleProfile profile,
        AssetDefinition asset,
        IEnumerable<ReferenceImage> library)
    {
        if (asset.Category != AssetCategory)
        {
            return PromptComposition.Rejected(
                CompositionErrorKind.CategoryMismatch,
                $"Recipe '{Key}' builds {AssetCategory} assets; '{asset.Key}' is {asset.Category}.");
        }

        if (profile.Key != StyleProfileKey || asset.StyleProfileId != profile.Id)
        {
            return PromptComposition.Rejected(
                CompositionErrorKind.StyleProfileMismatch,
                $"Recipe '{Key}' and asset '{asset.Key}' must both use style profile '{StyleProfileKey}'; got '{profile.Key}'.");
        }

        var style = profile.FindVersion(StyleProfileVersion);

        if (style is null)
        {
            return PromptComposition.Rejected(
                CompositionErrorKind.StyleProfileVersionMissing,
                $"Style profile '{profile.Key}' has no version {StyleProfileVersion}.");
        }

        var foreignColors = asset.Subject.DominantColors
            .Where(color => !style.IsInPalette(color))
            .ToList();

        if (foreignColors.Count > 0)
        {
            return PromptComposition.Rejected(
                CompositionErrorKind.ColorOutsidePalette,
                $"Colors outside the '{profile.Key}' palette: {string.Join(", ", foreignColors)}.");
        }

        var references = ConditioningSet.Select(library.Where(image => image.StyleProfileId == profile.Id));

        if (references.Count == 0)
        {
            return PromptComposition.Rejected(
                CompositionErrorKind.NoConditioningReferences,
                $"Style profile '{profile.Key}' has no approved original or historical reference to condition on.");
        }

        var text = ComposeText(style, asset, references.Count);
        var referenceIds = references.Select(image => image.Id).ToList();

        return PromptComposition.Composed(new ResolvedPrompt(text, referenceIds, CandidateCount));
    }

    private string ComposeText(StyleProfileVersion style, AssetDefinition asset, int referenceCount)
    {
        var blocks = new List<string>();

        blocks.AddRange(style.Sections.Select(section => section.ToPromptText()));
        blocks.Add($"Asset category: {AssetCategory.ToString().ToLowerInvariant()}");
        blocks.AddRange(SubjectDefaults.Select(section => section.ToPromptText()));
        blocks.Add(asset.Subject.ToPromptText());
        blocks.AddRange(ProductionConstraints.Select(section => section.ToPromptText()));
        blocks.Add($"Reference images: {referenceCount} attached.");
        blocks.Add(FinalRequest);

        return string.Join(BlockSeparator, blocks);
    }
}

using GameForge.Core.Assets;
using GameForge.Core.References;
using GameForge.Infrastructure.ArtDirection;

namespace GameForge.Infrastructure.Tests;

public sealed class ArtDirectionLoaderTests
{
    private const string ManifestPath = "references/manifest.json";
    private const string CandidateFile = "gen1-swordsman-01.webp";
    private const string StyleProfileFile = "style-profile.json";
    private const string PaletteFile = "palette.json";
    private const string RecipeFile = "recipes/character.concept.json";

    [Fact]
    public async Task LoadAsync_WatercolorDirectory_IsValid()
    {
        var result = await ArtDirectionLoader.LoadAsync(RepositoryPaths.WatercolorDirectory, CancellationToken.None);

        Assert.Empty(result.Errors);
        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task LoadAsync_WatercolorDirectory_ResolvesCharacterConceptRecipe()
    {
        var result = await ArtDirectionLoader.LoadAsync(RepositoryPaths.WatercolorDirectory, CancellationToken.None);

        var recipe = Assert.Single(result.Package?.Recipes ?? []);
        Assert.Equal("character.concept", recipe.Key.Value);
        Assert.Equal(AssetCategory.Character, recipe.AssetCategory);
        Assert.Equal(["Character design"], recipe.SubjectDefaults.Select(section => section.Heading));
        Assert.Equal(["Composition"], recipe.ProductionConstraints.Select(section => section.Heading));
        Assert.Equal(3, recipe.CandidateCount);
    }

    [Fact]
    public async Task LoadAsync_WatercolorDirectory_KeepsHistoricalReferenceAtGenerationZero()
    {
        var result = await ArtDirectionLoader.LoadAsync(RepositoryPaths.WatercolorDirectory, CancellationToken.None);

        var historical = Assert.Single(
            result.Package?.References ?? [],
            reference => reference.Kind == ReferenceKind.HistoricalBootstrap);
        Assert.Equal(0, historical.LibraryGeneration);
        Assert.StartsWith("historical/", historical.RelativePath, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadAsync_HistoricalImageAbsent_StaysValidAndMarksItNotPresent()
    {
        using var temporary = new TemporaryDirectory();
        var directory = RepositoryPaths.CopyWatercolorTo(temporary.Path);
        DeleteIfPresent(Path.Combine(directory, "references", "historical"));

        var result = await ArtDirectionLoader.LoadAsync(directory, CancellationToken.None);

        Assert.True(result.IsValid);
        Assert.Contains(result.Package?.References ?? [], reference => !reference.IsPresentLocally);
    }

    [Fact]
    public async Task LoadAsync_PromptEdited_ReportsNewVersionNeeded()
    {
        using var temporary = new TemporaryDirectory();
        var directory = RepositoryPaths.CopyWatercolorTo(temporary.Path);
        var stylePath = Path.Combine(directory, "style.md");
        var markdown = await File.ReadAllTextAsync(stylePath);
        await File.WriteAllTextAsync(stylePath, markdown.Replace("watercolor", "gouache", StringComparison.Ordinal));

        var result = await ArtDirectionLoader.LoadAsync(directory, CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("new style profile version", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LoadAsync_CandidateImageMissing_ReportsMissingFile()
    {
        using var temporary = new TemporaryDirectory();
        var directory = RepositoryPaths.CopyWatercolorTo(temporary.Path);
        File.Delete(Path.Combine(directory, "references", CandidateFile));

        var result = await ArtDirectionLoader.LoadAsync(directory, CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains(CandidateFile, StringComparison.Ordinal));
    }

    [Fact]
    public async Task LoadAsync_ApprovedWithoutDate_ReportsMissingApprovalDate()
    {
        using var temporary = new TemporaryDirectory();
        var directory = RepositoryPaths.CopyWatercolorTo(temporary.Path);
        var manifestPath = Path.Combine(directory, ManifestPath);
        var manifest = await File.ReadAllTextAsync(manifestPath);
        await File.WriteAllTextAsync(
            manifestPath,
            manifest.Replace("\"kind\": \"candidate\"", "\"kind\": \"approved\"", StringComparison.Ordinal));

        var result = await ArtDirectionLoader.LoadAsync(directory, CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("approvedOn", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LoadAsync_CandidateBytesChanged_ReportsHashMismatch()
    {
        using var temporary = new TemporaryDirectory();
        var directory = RepositoryPaths.CopyWatercolorTo(temporary.Path);
        await File.AppendAllTextAsync(Path.Combine(directory, "references", CandidateFile), "tampered");

        var result = await ArtDirectionLoader.LoadAsync(directory, CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("hashes to", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(StyleProfileFile, "\"palette\": \"palette.json\",", "", "style-profile.json: palette file is required")]
    [InlineData(StyleProfileFile, "\"palette.json\"", "\"missing.json\"", "missing.json: file not found")]
    [InlineData(StyleProfileFile, "\"Avoid\"", "\"Avoidance\"", "no prompt section named 'Avoidance'")]
    [InlineData(StyleProfileFile, "\"Avoid\"", "\"Avoid\", \"avoid\"", "style-profile.json: Entries must have distinct names")]
    [InlineData(StyleProfileFile, "\"section\": \"Original prompt\",", "", "style-profile.json: source needs path, section and sha256")]
    [InlineData(StyleProfileFile, "\"Original prompt\"", "\"Open decision\"", "style.md: no blockquote under '## Open decision'")]
    [InlineData(StyleProfileFile, "\"name\": \"Watercolor 1996\",", "\"name\": \" \",", "style-profile.json: key, name and permanent sections are required")]
    [InlineData(StyleProfileFile, "\"references\": \"references/manifest.json\"", "\"notes\": \"references/manifest.json\"", "style-profile.json: references manifest is required")]
    [InlineData(PaletteFile, "{ \"name\": \"vermilion\", \"hex\": null }", "{ \"name\": \"vermilion\", \"hex\": \"red\" }", "#rrggbb")]
    [InlineData(ManifestPath, "\"kind\": \"candidate\"", "\"kind\": \"draft\"", "every image needs file")]
    [InlineData(ManifestPath, "80a1e538", "80A1E538", "lowercase hexadecimal characters")]
    [InlineData(ManifestPath, "\"historical/gen0-historical-01.webp\"", "\"historical\\\\gen0-historical-01.webp\"", "must be a relative path")]
    [InlineData(ManifestPath, "\"gen1-swordsman-01.webp\"", "\"../gen1-swordsman-01.webp\"", "must be a relative path")]
    [InlineData(ManifestPath, "\"generation\": 1", "\"generation\": 0", "at generation 0;")]
    [InlineData(ManifestPath, "\"generation\": 0", "\"generation\": 1", "at generation 1;")]
    [InlineData(RecipeFile, "[\"Composition\"]", "[\"Layout\"]", "no prompt section named 'Layout'")]
    [InlineData(RecipeFile, "\"assetCategory\": \"character\"", "\"assetCategory\": \"vehicle\"", "'vehicle' is not an asset category")]
    [InlineData(RecipeFile, "\"Opening\"", "\"Epilogue\"", "final request 'Epilogue'")]
    [InlineData(RecipeFile, "\"key\": \"character.concept\"", "\"key\": \"Character.Concept\"", "is not a slug")]
    [InlineData(RecipeFile, "\"version\": 1,", "\"version\": 0,", "character.concept.json: definition.Version")]
    [InlineData(RecipeFile, "\"candidateCount\": 3", "\"candidateCount\": 0", "character.concept.json: definition.CandidateCount")]
    [InlineData(RecipeFile, "\"subjectDefaults\": [\"Character design\"],", "", "character.concept.json: a section list is missing")]
    public async Task LoadAsync_InvalidDefinition_ReportsError(
        string relativeFile,
        string original,
        string replacement,
        string expectedFragment)
    {
        using var temporary = new TemporaryDirectory();
        var directory = await CopyWithEditAsync(temporary.Path, new FileEdit(relativeFile, original, replacement));

        var result = await ArtDirectionLoader.LoadAsync(directory, CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains(expectedFragment, StringComparison.Ordinal));
    }

    [Fact]
    public async Task LoadAsync_StyleProfileMissing_ReportsFileNotFound()
    {
        using var temporary = new TemporaryDirectory();
        var directory = RepositoryPaths.CopyWatercolorTo(temporary.Path);
        File.Delete(Path.Combine(directory, StyleProfileFile));

        var result = await ArtDirectionLoader.LoadAsync(directory, CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("style-profile.json: file not found", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LoadAsync_RecipeIsJsonNull_ReportsEmptyDocument()
    {
        using var temporary = new TemporaryDirectory();
        var directory = RepositoryPaths.CopyWatercolorTo(temporary.Path);
        await File.WriteAllTextAsync(Path.Combine(directory, RecipeFile), "null");

        var result = await ArtDirectionLoader.LoadAsync(directory, CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("character.concept.json: empty document", StringComparison.Ordinal));
    }

    private static async Task<string> CopyWithEditAsync(string temporaryPath, FileEdit edit)
    {
        var directory = RepositoryPaths.CopyWatercolorTo(temporaryPath);
        var path = Path.Combine(directory, edit.RelativeFile);
        var text = await File.ReadAllTextAsync(path);

        Assert.Contains(edit.Original, text, StringComparison.Ordinal);

        await File.WriteAllTextAsync(path, text.Replace(edit.Original, edit.Replacement, StringComparison.Ordinal));

        return directory;
    }

    private sealed record FileEdit(string RelativeFile, string Original, string Replacement);

    private static void DeleteIfPresent(string directory)
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}

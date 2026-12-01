using GameForge.Core.Assets;
using GameForge.Core.References;
using GameForge.Infrastructure.ArtDirection;

namespace GameForge.Infrastructure.Tests;

public sealed class ArtDirectionLoaderTests
{
    private const string ManifestPath = "references/manifest.json";
    private const string CandidateFile = "gen0-swordsman-01.webp";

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

    private static void DeleteIfPresent(string directory)
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}

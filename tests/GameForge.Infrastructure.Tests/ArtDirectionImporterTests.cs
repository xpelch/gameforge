using GameForge.Core.Common;
using GameForge.Core.Styles;
using GameForge.Infrastructure.ArtDirection;
using Microsoft.EntityFrameworkCore;

namespace GameForge.Infrastructure.Tests;

[Collection(PostgresGroup.Name)]
public sealed class ArtDirectionImporterTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset ImportedAt = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly ProjectTarget Target = new("GameForge demo", new Slug("gameforge-demo"));

    [Fact]
    public async Task ImportAsync_EmptyDatabase_AddsEveryManifestEntry()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();

        var result = await ImportAsync(connectionString, package);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.ProjectsAdded);
        Assert.Equal(1, result.StyleVersionsAdded);
        Assert.Equal(package.References.Count, result.ReferencesAdded);
        Assert.Equal(package.Recipes.Count, result.RecipesAdded);
    }

    [Fact]
    public async Task ImportAsync_SecondRun_AddsNothing()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();
        await ImportAsync(connectionString, package);

        var result = await ImportAsync(connectionString, package);

        Assert.Equal(new ArtDirectionImportResult(0, 0, 0, 0, 0, []), result with { Conflicts = [] });
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task ImportAsync_PromptChangedUnderSameVersion_ReportsConflictAndSavesNothing()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();
        await ImportAsync(connectionString, package);
        var edited = package with
        {
            Content = new StyleProfileContent(
                package.Content.OriginalPrompt + "\nEdited.",
                package.Content.PermanentSections,
                package.Content.Palette),
        };

        var result = await ImportAsync(connectionString, edited);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Conflicts, conflict => conflict.Contains("new version number", StringComparison.Ordinal));
        await using var context = PostgresFixture.CreateContext(connectionString);
        Assert.Equal(1, await context.StyleProfileVersions.CountAsync());
    }

    private static async Task<ArtDirectionPackage> LoadWatercolorAsync()
    {
        var loaded = await ArtDirectionLoader.LoadAsync(RepositoryPaths.WatercolorDirectory, CancellationToken.None);
        return loaded.Package ?? throw new InvalidOperationException(string.Join("; ", loaded.Errors));
    }

    private static async Task<ArtDirectionImportResult> ImportAsync(string connectionString, ArtDirectionPackage package)
    {
        await using var context = PostgresFixture.CreateContext(connectionString);
        var importer = new ArtDirectionImporter(context, new FixedTimeProvider(ImportedAt));
        return await importer.ImportAsync(Target, package, CancellationToken.None);
    }
}

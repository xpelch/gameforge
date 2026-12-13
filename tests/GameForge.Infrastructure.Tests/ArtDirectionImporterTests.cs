using GameForge.Core.Common;
using GameForge.Core.References;
using GameForge.Core.Styles;
using GameForge.Infrastructure.ArtDirection;
using Microsoft.EntityFrameworkCore;

namespace GameForge.Infrastructure.Tests;

[Collection(PostgresGroup.Name)]
public sealed class ArtDirectionImporterTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset ImportedAt = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly ApprovedOn = new(2026, 11, 29);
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
    public async Task ImportAsync_LivingIllustratedFantasyAfterWatercolor_AddsIndependentRecipe()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var watercolor = await LoadWatercolorAsync();
        var firstImport = await ImportAsync(connectionString, watercolor);
        Assert.True(firstImport.Succeeded);
        var package = await LivingIllustratedFantasyTests.LoadPackageAsync();

        var result = await ImportAsync(connectionString, package);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.StyleVersionsAdded);
        Assert.Equal(1, result.RecipesAdded);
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
        var content = package.Content;
        var edited = package with
        {
            Content = new StyleProfileContent(content.OriginalPrompt + "\nEdited.", content.PermanentSections, content.Palette),
        };

        var result = await ImportAsync(connectionString, edited);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Conflicts, conflict => conflict.Contains("new version number", StringComparison.Ordinal));
        await using var context = PostgresFixture.CreateContext(connectionString);
        Assert.Equal(1, await context.StyleProfileVersions.CountAsync());
    }

    [Fact]
    public async Task ImportAsync_PaletteChangedUnderSameVersion_ReportsConflict()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();
        await ImportAsync(connectionString, package);
        var content = package.Content;
        var edited = package with
        {
            Content = new StyleProfileContent(
                content.OriginalPrompt,
                content.PermanentSections,
                [.. content.Palette, new PaletteColor("added color", hex: null)]),
        };

        var result = await ImportAsync(connectionString, edited);

        Assert.Contains(result.Conflicts, conflict => conflict.Contains("version 1 is stored with other content", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ImportAsync_VersionSkippedOnEmptyDatabase_ReportsConflictAndSavesNothing()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();

        var result = await ImportAsync(connectionString, package with { Version = 2 });

        Assert.Contains(result.Conflicts, conflict => conflict.Contains("can publish version 1 next", StringComparison.Ordinal));
        await using var context = PostgresFixture.CreateContext(connectionString);
        Assert.Equal(0, await context.Projects.CountAsync());
        Assert.Equal(0, await context.ReferenceImages.CountAsync());
    }

    [Fact]
    public async Task ImportAsync_ReferenceHashChanged_ReportsConflictAndKeepsStoredHash()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();
        await ImportAsync(connectionString, package);
        var candidate = CandidateOf(package);
        var edited = WithReference(package, candidate with { Sha256 = Sha256Hash.OfText("edited image") });

        var result = await ImportAsync(connectionString, edited);

        Assert.Contains(result.Conflicts, conflict => conflict.Contains("is stored with hash", StringComparison.Ordinal));
        var stored = await FindReferenceAsync(connectionString, candidate.RelativePath);
        Assert.Equal(candidate.Sha256, stored.Sha256);
    }

    [Fact]
    public async Task ImportAsync_CandidateApprovedInManifest_ApprovesStoredReference()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();
        await ImportAsync(connectionString, package);
        var candidate = CandidateOf(package);
        var approved = WithReference(package, candidate with { Kind = ReferenceKind.ApprovedOriginal, ApprovedOn = ApprovedOn });

        var result = await ImportAsync(connectionString, approved);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.ReferencesApproved);
        var stored = await FindReferenceAsync(connectionString, candidate.RelativePath);
        Assert.Equal((ReferenceKind.ApprovedOriginal, ApprovedOn), (stored.Kind, stored.ApprovedOn));
    }

    [Fact]
    public async Task ImportAsync_GenerationChangedUnderSameHash_ReportsConflict()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();
        await ImportAsync(connectionString, package);
        var candidate = CandidateOf(package);
        var edited = WithReference(package, candidate with { LibraryGeneration = candidate.LibraryGeneration + 1 });

        var result = await ImportAsync(connectionString, edited);

        Assert.Contains(result.Conflicts, conflict => conflict.Contains("the manifest says Candidate generation 2", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ImportAsync_ApprovedEntryOnFirstImport_StoresApprovedReference()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();
        var candidate = CandidateOf(package);
        var approved = WithReference(package, candidate with { Kind = ReferenceKind.ApprovedOriginal, ApprovedOn = ApprovedOn });

        var result = await ImportAsync(connectionString, approved);

        Assert.True(result.Succeeded);
        var stored = await FindReferenceAsync(connectionString, candidate.RelativePath);
        Assert.Equal((ReferenceKind.ApprovedOriginal, ApprovedOn), (stored.Kind, stored.ApprovedOn));
    }

    [Fact]
    public async Task ImportAsync_DuplicateReferencePath_ReportsConflictAndSavesNothing()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();
        var duplicated = package with { References = [.. package.References, CandidateOf(package)] };

        var result = await ImportAsync(connectionString, duplicated);

        Assert.Contains(result.Conflicts, conflict => conflict.Contains("listed more than once", StringComparison.Ordinal));
        await using var context = PostgresFixture.CreateContext(connectionString);
        Assert.Equal(0, await context.Projects.CountAsync());
    }

    [Fact]
    public async Task ImportAsync_DuplicateRecipe_ReportsConflictAndSavesNothing()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();
        var duplicated = package with { Recipes = [.. package.Recipes, package.Recipes[0]] };

        var result = await ImportAsync(connectionString, duplicated);

        Assert.Contains(result.Conflicts, conflict => conflict.Contains("defined more than once", StringComparison.Ordinal));
        await using var context = PostgresFixture.CreateContext(connectionString);
        Assert.Equal(0, await context.Projects.CountAsync());
        Assert.Equal(0, await context.GenerationRecipes.CountAsync());
    }

    [Fact]
    public async Task ImportAsync_RecipeChangedUnderSameVersion_ReportsConflict()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var package = await LoadWatercolorAsync();
        await ImportAsync(connectionString, package);
        var recipe = package.Recipes[0];
        var edited = package with { Recipes = [recipe with { CandidateCount = recipe.CandidateCount + 1 }] };

        var result = await ImportAsync(connectionString, edited);

        Assert.Contains(result.Conflicts, conflict => conflict.Contains("A changed recipe needs a new version number", StringComparison.Ordinal));
    }

    private static ReferenceEntry CandidateOf(ArtDirectionPackage package) =>
        package.References.First(entry => entry.Kind == ReferenceKind.Candidate);

    private static ArtDirectionPackage WithReference(ArtDirectionPackage package, ReferenceEntry replacement) =>
        package with
        {
            References = [.. package.References.Select(entry => entry.RelativePath == replacement.RelativePath ? replacement : entry)],
        };

    private static async Task<ReferenceImage> FindReferenceAsync(string connectionString, string relativePath)
    {
        await using var context = PostgresFixture.CreateContext(connectionString);
        return await context.ReferenceImages.SingleAsync(image => image.RelativePath == relativePath);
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

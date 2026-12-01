using GameForge.Core.Assets;
using GameForge.Core.Common;
using GameForge.Core.Projects;
using GameForge.Core.Recipes;
using GameForge.Core.References;
using GameForge.Core.Styles;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GameForge.Infrastructure.Tests;

[Collection(PostgresGroup.Name)]
public sealed class PersistenceTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly Sha256Hash ImageHash = Sha256Hash.OfText("image bytes");

    [Fact]
    public async Task Model_AfterInitialMigration_HasNoPendingChanges()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await using var context = PostgresFixture.CreateContext(connectionString);

        var hasPendingChanges = context.Database.HasPendingModelChanges();

        Assert.False(hasPendingChanges);
    }

    [Fact]
    public async Task StyleProfile_SavedWithVersion_ReloadsPromptSectionsAndPalette()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var graph = await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);

        var profile = await context.StyleProfiles.SingleAsync(stored => stored.Id == graph.Profile.Id);

        var version = Assert.Single(profile.Versions);
        Assert.Equal(Prompt, version.OriginalPrompt);
        Assert.Equal(Sha256Hash.OfText(Prompt), version.SourceSha256);
        Assert.Equal(["Art direction"], version.Sections.Select(section => section.Heading));
        Assert.Equal(["Ochre", "Rust", "Slate blue"], version.Palette.Select(color => color.Name));
        Assert.All(version.Palette, color => Assert.Null(color.Hex));
    }

    [Fact]
    public async Task ReferenceImage_SavedApproved_ReloadsKindAndDate()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var graph = await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);

        var reference = await context.ReferenceImages.SingleAsync(stored => stored.Id == graph.Reference.Id);

        Assert.Equal(ReferenceKind.ApprovedOriginal, reference.Kind);
        Assert.Equal(new DateOnly(2026, 11, 30), reference.ApprovedOn);
        Assert.Equal(ImageHash, reference.Sha256);
        Assert.Equal(1, reference.LibraryGeneration);
    }

    [Fact]
    public async Task AssetDefinition_Saved_ReloadsSubject()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var graph = await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);

        var asset = await context.AssetDefinitions.SingleAsync(stored => stored.Id == graph.Asset.Id);

        Assert.Equal(AssetCategory.Character, asset.Category);
        Assert.Equal(graph.Asset.Subject.ToPromptText(), asset.Subject.ToPromptText());
    }

    [Fact]
    public async Task GenerationRecipe_Saved_ReloadsSectionsAndFinalRequest()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var graph = await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);

        var recipe = await context.GenerationRecipes.SingleAsync(stored => stored.Id == graph.Recipe.Id);

        Assert.Equal(["Composition"], recipe.ProductionConstraints.Select(section => section.Heading));
        Assert.Equal("Create an original illustration.", recipe.FinalRequest);
        Assert.Equal(3, recipe.CandidateCount);
    }

    [Fact]
    public async Task Projects_SameSlugTwice_RejectsSecondInsert()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await using var context = PostgresFixture.CreateContext(connectionString);
        context.Projects.Add(Project.Create("First", new Slug("demo"), CreatedAt));
        context.Projects.Add(Project.Create("Second", new Slug("demo"), CreatedAt));

        var save = () => context.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateException>(save);
    }

    [Fact]
    public async Task StyleProfiles_SameKeyInProjectTwice_RejectsSecondInsert()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var graph = await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);
        context.StyleProfiles.Add(StyleProfile.Create(graph.Profile.ProjectId, graph.Profile.Key, "Duplicate"));

        var save = () => context.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateException>(save);
    }

    [Fact]
    public async Task StyleProfileVersions_SameNumberTwice_RejectsSecondInsert()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var graph = await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);
        var profile = await context.StyleProfiles
            .IgnoreAutoIncludes()
            .SingleAsync(stored => stored.Id == graph.Profile.Id);
        context.Add(profile.PublishVersion(1, Content(), CreatedAt));

        var save = () => context.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateException>(save);
    }

    [Fact]
    public async Task ReferenceImages_SamePathInProfileTwice_RejectsSecondInsert()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var graph = await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);
        context.ReferenceImages.Add(
            ReferenceImage.Candidate(graph.Profile.Id, graph.Reference.RelativePath, ImageHash, 1));

        var save = () => context.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateException>(save);
    }

    [Fact]
    public async Task AssetDefinitions_SameKeyInProjectTwice_RejectsSecondInsert()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var graph = await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);
        context.AssetDefinitions.Add(Swordsman(graph.Profile));

        var save = () => context.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateException>(save);
    }

    [Fact]
    public async Task GenerationRecipes_SameKeyAndVersionTwice_RejectsSecondInsert()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);
        context.GenerationRecipes.Add(GenerationRecipe.Define(ConceptRecipe()));

        var save = () => context.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateException>(save);
    }

    [Fact]
    public async Task StyleProfile_Deleted_RemovesItsVersionsAndReferences()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var graph = await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);
        await context.AssetDefinitions.ExecuteDeleteAsync();

        await context.StyleProfiles.Where(stored => stored.Id == graph.Profile.Id).ExecuteDeleteAsync();

        Assert.Equal(0, await context.StyleProfileVersions.CountAsync());
        Assert.Equal(0, await context.ReferenceImages.CountAsync());
    }

    [Fact]
    public async Task StyleProfile_DeletedWhileAnAssetUsesIt_RejectsDelete()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var graph = await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);

        var delete = () => context.StyleProfiles.Where(stored => stored.Id == graph.Profile.Id).ExecuteDeleteAsync();

        await AssertForeignKeyViolationAsync("FK_asset_definitions_style_profiles_StyleProfileId", delete);
    }

    [Fact]
    public async Task Project_DeletedWhileAStyleProfileBelongsToIt_RejectsDelete()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await SaveGraphAsync(connectionString);
        await using var context = PostgresFixture.CreateContext(connectionString);
        await context.AssetDefinitions.ExecuteDeleteAsync();

        var delete = () => context.Projects.ExecuteDeleteAsync();

        await AssertForeignKeyViolationAsync("FK_style_profiles_projects_ProjectId", delete);
    }

    [Fact]
    public async Task Project_DeletedWhileAnAssetBelongsToIt_RejectsDelete()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var styleOwner = Project.Create("Styles", new Slug("styles"), CreatedAt);
        var assetOwner = Project.Create("Demo", new Slug("demo"), CreatedAt);
        var profile = StyleProfile.Create(styleOwner.Id, new Slug("watercolor-1996"), "Watercolor 1996");
        var asset = AssetDefinition.Create(
            assetOwner.Id,
            profile.Id,
            new Slug("swordsman"),
            "Swordsman",
            AssetCategory.Character,
            new AssetSubject("A wandering swordsman", ["Ochre", "Rust"], personality: null, distinctiveFeatures: null));
        await using var context = PostgresFixture.CreateContext(connectionString);
        context.AddRange(styleOwner, assetOwner, profile, asset);
        await context.SaveChangesAsync();

        var delete = () => context.Projects.Where(stored => stored.Id == assetOwner.Id).ExecuteDeleteAsync();

        await AssertForeignKeyViolationAsync("FK_asset_definitions_projects_ProjectId", delete);
    }

    private static async Task AssertForeignKeyViolationAsync(
        string constraintName,
        Func<Task<int>> delete)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(delete);

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
        Assert.Equal(constraintName, exception.ConstraintName);
    }

    private const string Prompt = "Create an original illustration.\n\n**Art direction:** Soft watercolor on paper.";

    private static async Task<SavedGraph> SaveGraphAsync(string connectionString)
    {
        var project = Project.Create("Demo", new Slug("demo"), CreatedAt);
        var profile = StyleProfile.Create(project.Id, new Slug("watercolor-1996"), "Watercolor 1996");
        profile.PublishVersion(1, Content(), CreatedAt);
        var reference = ReferenceImage.Candidate(profile.Id, "gen1-swordsman-01.webp", ImageHash, 1);
        reference.Approve(new DateOnly(2026, 11, 30));
        var asset = Swordsman(profile);
        var recipe = GenerationRecipe.Define(ConceptRecipe());

        await using var context = PostgresFixture.CreateContext(connectionString);
        context.AddRange(project, profile, reference, asset, recipe);
        await context.SaveChangesAsync();

        return new SavedGraph(profile, reference, asset, recipe);
    }

    private static AssetDefinition Swordsman(StyleProfile profile) =>
        AssetDefinition.Create(
            profile.ProjectId,
            profile.Id,
            new Slug("swordsman"),
            "Swordsman",
            AssetCategory.Character,
            new AssetSubject("A wandering swordsman", ["Ochre", "Rust"], personality: "Calm", distinctiveFeatures: null));

    private static StyleProfileContent Content() =>
        new(
            Prompt,
            [new StyleSection("Art direction", "Soft watercolor on paper.")],
            [new PaletteColor("Ochre", hex: null), new PaletteColor("Rust", hex: null), new PaletteColor("Slate blue", hex: null)]);

    private static RecipeDefinition ConceptRecipe() =>
        new(
            new Slug("character.concept"),
            Version: 1,
            AssetCategory.Character,
            new Slug("watercolor-1996"),
            StyleProfileVersion: 1,
            CandidateCount: 3,
            SubjectDefaults: [],
            ProductionConstraints: [new StyleSection("Composition", "Single character, plain background.")],
            FinalRequest: "Create an original illustration.");

    private sealed record SavedGraph(
        StyleProfile Profile,
        ReferenceImage Reference,
        AssetDefinition Asset,
        GenerationRecipe Recipe);
}

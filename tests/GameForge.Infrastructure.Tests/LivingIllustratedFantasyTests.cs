using GameForge.Core.Assets;
using GameForge.Core.Common;
using GameForge.Core.Projects;
using GameForge.Core.Recipes;
using GameForge.Core.References;
using GameForge.Core.Styles;
using GameForge.Infrastructure.ArtDirection;

namespace GameForge.Infrastructure.Tests;

public sealed class LivingIllustratedFantasyTests
{
    private const string ProfileKey = "living-illustrated-fantasy";
    private static readonly DateTimeOffset PublishedAt = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task LoadAsync_IllustrationProfile_SelectsOrderedPermanentSections()
    {
        var package = await LoadPackageAsync();

        Assert.Equal(
            ["Art direction", "Shape language", "Watercolor", "Linework", "Color and light", "Avoid"],
            package.Content.PermanentSections.Select(section => section.Heading));
    }

    [Fact]
    public async Task Compose_InitialPackageWithoutAnAnchor_RequiresConditioningReferences()
    {
        var package = await LoadPackageAsync();
        Assert.Empty(package.References);
        var profile = Publish(package);
        var recipe = GenerationRecipe.Define(Assert.Single(package.Recipes));

        var result = recipe.Compose(profile, Courier(profile), []);

        Assert.Null(result.Prompt);
        Assert.Equal(CompositionErrorKind.NoConditioningReferences, result.Error?.Kind);
    }

    [Fact]
    public async Task Compose_OnlyForeignAnchor_RejectsUnconditionedRequest()
    {
        var package = await LoadPackageAsync();
        var profile = Publish(package);
        var recipe = GenerationRecipe.Define(Assert.Single(package.Recipes));
        var otherProfile = StyleProfile.Create(profile.ProjectId, new Slug("watercolor-1996"), "Watercolor 1996");
        var foreignAnchor = TestAnchor(otherProfile);

        var result = recipe.Compose(profile, Courier(profile), [foreignAnchor]);

        Assert.Null(result.Prompt);
        Assert.Equal(CompositionErrorKind.NoConditioningReferences, result.Error?.Kind);
    }

    [Fact]
    public async Task Compose_ApprovedTestAnchor_UsesPinnedIllustrationAndCharacterBrief()
    {
        var package = await LoadPackageAsync();
        var profile = Publish(package);
        var recipe = GenerationRecipe.Define(Assert.Single(package.Recipes));
        var anchor = TestAnchor(profile);

        var result = recipe.Compose(profile, Courier(profile), [anchor]);

        var prompt = Assert.IsType<ResolvedPrompt>(result.Prompt);
        Assert.Equal(3, prompt.CandidateCount);
        Assert.Equal([anchor.Id], prompt.ReferenceImageIds);
        Assert.Contains("warm sepia ink", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("unpainted paper", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Character design", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Subject: An orchard courier", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Composition", prompt.Text, StringComparison.Ordinal);
        var opening = package.Content.OriginalPrompt.Split("\n\n", 2, StringSplitOptions.None)[0];
        Assert.EndsWith("\n\n" + opening, prompt.Text, StringComparison.Ordinal);
    }

    internal static async Task<ArtDirectionPackage> LoadPackageAsync()
    {
        var directory = Path.Combine(RepositoryPaths.Root, "art-direction", ProfileKey);
        var result = await ArtDirectionLoader.LoadAsync(directory, CancellationToken.None);
        Assert.Empty(result.Errors);
        var package = Assert.IsType<ArtDirectionPackage>(result.Package);
        Assert.Equal(ProfileKey, package.Key.Value);
        Assert.DoesNotContain(package.References, entry => entry.Kind == ReferenceKind.HistoricalBootstrap);
        return package;
    }

    private static StyleProfile Publish(ArtDirectionPackage package)
    {
        var profile = StyleProfile.Create(ProjectId.New(), package.Key, package.Name);
        profile.PublishVersion(package.Version, package.Content, PublishedAt);
        return profile;
    }

    private static AssetDefinition Courier(StyleProfile profile) =>
        AssetDefinition.Create(
            profile.ProjectId,
            profile.Id,
            new Slug("orchard-courier"),
            "Courier",
            AssetCategory.Character,
            new AssetSubject("An orchard courier", ["terracotta red", "sage green", "warm cream"], null, null));

    private static ReferenceImage TestAnchor(StyleProfile profile)
    {
        var anchor = ReferenceImage.Candidate(profile.Id, "test.webp", Sha256Hash.OfText("test image"), 1);
        anchor.Approve(DateOnly.FromDateTime(PublishedAt.UtcDateTime));
        return anchor;
    }
}

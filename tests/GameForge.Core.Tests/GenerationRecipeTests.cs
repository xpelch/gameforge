using GameForge.Core.Assets;
using GameForge.Core.Common;
using GameForge.Core.Projects;
using GameForge.Core.Recipes;
using GameForge.Core.References;
using GameForge.Core.Styles;

namespace GameForge.Core.Tests;

public sealed class GenerationRecipeTests
{
    [Fact]
    public void Compose_ValidInputs_OrdersBlocksFromStyleToFinalRequest()
    {
        var profile = DomainFixtures.PublishedProfile();
        var asset = DomainFixtures.Character(profile, DomainFixtures.Subject("Ochre", "Rust"));
        var historical = HistoricalFor(profile);
        var recipe = GenerationRecipe.Define(DomainFixtures.CharacterConcept());

        var composition = recipe.Compose(profile, asset, [historical]);

        Assert.Null(composition.Error);
        var prompt = Assert.IsType<ResolvedPrompt>(composition.Prompt);
        Assert.Equal(
            "Art direction: Soft watercolor on paper.\n\n"
            + "Linework: Thin ink outlines.\n\n"
            + "Asset category: character\n\n"
            + "Character design: Full body.\n\n"
            + "Subject: A wandering swordsman\nDominant colors: Ochre, Rust\nPersonality: Calm\n\n"
            + "Composition: Single character, plain background.\n\n"
            + "Reference images: 1 attached.\n\n"
            + "Create an original illustration.",
            prompt.Text);
        Assert.Equal([historical.Id], prompt.ReferenceImageIds);
        Assert.Equal(3, prompt.CandidateCount);
    }

    [Fact]
    public void Compose_AssetOfOtherCategory_RejectsCategoryMismatch()
    {
        var profile = DomainFixtures.PublishedProfile();
        var monster = AssetDefinition.Create(
            profile.ProjectId,
            profile.Id,
            new Slug("slime"),
            "Slime",
            AssetCategory.Monster,
            DomainFixtures.Subject("Ochre", "Rust"));
        var recipe = GenerationRecipe.Define(DomainFixtures.CharacterConcept());

        var composition = recipe.Compose(profile, monster, [HistoricalFor(profile)]);

        AssertRejected(CompositionErrorKind.CategoryMismatch, composition);
    }

    [Fact]
    public void Compose_ProfileWithOtherKey_RejectsStyleProfileMismatch()
    {
        var other = StyleProfile.Create(ProjectId.New(), new Slug("ink-2001"), "Ink 2001");
        other.PublishVersion(1, DomainFixtures.Content(), DomainFixtures.PublishedAt);
        var asset = DomainFixtures.Character(other, DomainFixtures.Subject("Ochre", "Rust"));
        var recipe = GenerationRecipe.Define(DomainFixtures.CharacterConcept());

        var composition = recipe.Compose(other, asset, [HistoricalFor(other)]);

        AssertRejected(CompositionErrorKind.StyleProfileMismatch, composition);
    }

    [Fact]
    public void Compose_AssetBoundToAnotherProfile_RejectsStyleProfileMismatch()
    {
        var profile = DomainFixtures.PublishedProfile();
        var elsewhere = DomainFixtures.PublishedProfile();
        var asset = DomainFixtures.Character(elsewhere, DomainFixtures.Subject("Ochre", "Rust"));
        var recipe = GenerationRecipe.Define(DomainFixtures.CharacterConcept());

        var composition = recipe.Compose(profile, asset, [HistoricalFor(profile)]);

        AssertRejected(CompositionErrorKind.StyleProfileMismatch, composition);
    }

    [Fact]
    public void Compose_PinnedVersionNotPublished_RejectsStyleProfileVersionMissing()
    {
        var profile = DomainFixtures.PublishedProfile();
        var asset = DomainFixtures.Character(profile, DomainFixtures.Subject("Ochre", "Rust"));
        var recipe = GenerationRecipe.Define(DomainFixtures.CharacterConcept(styleProfileVersion: 2));

        var composition = recipe.Compose(profile, asset, [HistoricalFor(profile)]);

        AssertRejected(CompositionErrorKind.StyleProfileVersionMissing, composition);
    }

    [Fact]
    public void Compose_ColorOutsidePalette_RejectsAndNamesColor()
    {
        var profile = DomainFixtures.PublishedProfile();
        var asset = DomainFixtures.Character(profile, DomainFixtures.Subject("Ochre", "Neon pink"));
        var recipe = GenerationRecipe.Define(DomainFixtures.CharacterConcept());

        var composition = recipe.Compose(profile, asset, [HistoricalFor(profile)]);

        AssertRejected(CompositionErrorKind.ColorOutsidePalette, composition);
        Assert.Contains("Neon pink", composition.Error?.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Compose_ReferencesOfAnotherProfileOnly_RejectsNoConditioningReferences()
    {
        var profile = DomainFixtures.PublishedProfile();
        var asset = DomainFixtures.Character(profile, DomainFixtures.Subject("Ochre", "Rust"));
        var foreign = ReferenceImage.HistoricalBootstrap(StyleProfileId.New(), "historical/other.webp", DomainFixtures.SomeHash);
        var recipe = GenerationRecipe.Define(DomainFixtures.CharacterConcept());

        var composition = recipe.Compose(profile, asset, [foreign]);

        AssertRejected(CompositionErrorKind.NoConditioningReferences, composition);
    }

    [Fact]
    public void Define_ZeroVersion_Throws()
    {
        var definition = DomainFixtures.CharacterConcept() with { Version = 0 };

        Assert.Throws<ArgumentOutOfRangeException>(() => GenerationRecipe.Define(definition));
    }

    [Fact]
    public void Define_ZeroStyleProfileVersion_Throws()
    {
        var definition = DomainFixtures.CharacterConcept(styleProfileVersion: 0);

        Assert.Throws<ArgumentOutOfRangeException>(() => GenerationRecipe.Define(definition));
    }

    [Fact]
    public void Define_PaddedFinalRequest_StoresItTrimmed()
    {
        var definition = DomainFixtures.CharacterConcept() with { FinalRequest = "  Create an original illustration.  " };

        var recipe = GenerationRecipe.Define(definition);

        Assert.Equal("Create an original illustration.", recipe.FinalRequest);
    }

    [Fact]
    public void Define_ZeroCandidates_Throws()
    {
        var definition = DomainFixtures.CharacterConcept() with { CandidateCount = 0 };

        Assert.Throws<ArgumentOutOfRangeException>(() => GenerationRecipe.Define(definition));
    }

    [Fact]
    public void Define_BlankFinalRequest_Throws()
    {
        var definition = DomainFixtures.CharacterConcept() with { FinalRequest = " " };

        Assert.Throws<ArgumentException>(() => GenerationRecipe.Define(definition));
    }

    [Fact]
    public void IsDefinedBy_SameDefinitionWithPaddedFinalRequest_ReturnsTrue()
    {
        var recipe = GenerationRecipe.Define(DomainFixtures.CharacterConcept());
        var definition = DomainFixtures.CharacterConcept() with { FinalRequest = "  Create an original illustration.  " };

        var matches = recipe.IsDefinedBy(definition);

        Assert.True(matches);
    }

    public static TheoryData<RecipeDefinition> ChangedDefinitions =>
        new()
        {
            DomainFixtures.CharacterConcept() with { Key = new Slug("character.portrait") },
            DomainFixtures.CharacterConcept() with { Version = 2 },
            DomainFixtures.CharacterConcept() with { AssetCategory = AssetCategory.Monster },
            DomainFixtures.CharacterConcept() with { StyleProfileKey = new Slug("ink-2001") },
            DomainFixtures.CharacterConcept(styleProfileVersion: 2),
            DomainFixtures.CharacterConcept() with { CandidateCount = 4 },
            DomainFixtures.CharacterConcept() with { SubjectDefaults = [new StyleSection("Character design", "Half body.")] },
            DomainFixtures.CharacterConcept() with { ProductionConstraints = [new StyleSection("Composition", "Two characters.")] },
            DomainFixtures.CharacterConcept() with { FinalRequest = "Create a new illustration." },
        };

    [Theory]
    [MemberData(nameof(ChangedDefinitions))]
    public void IsDefinedBy_DefinitionChangedInOneMember_ReturnsFalse(RecipeDefinition definition)
    {
        var recipe = GenerationRecipe.Define(DomainFixtures.CharacterConcept());

        var matches = recipe.IsDefinedBy(definition);

        Assert.False(matches);
    }

    private static ReferenceImage HistoricalFor(StyleProfile profile) =>
        ReferenceImage.HistoricalBootstrap(profile.Id, "historical/gen0-historical-01.webp", DomainFixtures.SomeHash);

    private static void AssertRejected(CompositionErrorKind expected, PromptComposition composition)
    {
        Assert.Null(composition.Prompt);
        Assert.Equal(expected, composition.Error?.Kind);
    }
}

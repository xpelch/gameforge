using GameForge.Core.Assets;
using GameForge.Core.Common;
using GameForge.Core.Projects;
using GameForge.Core.Recipes;
using GameForge.Core.References;
using GameForge.Core.Styles;

namespace GameForge.Core.Tests;

internal static class DomainFixtures
{
    public const string OriginalPrompt =
        "Create an original illustration.\n\n"
        + "**Art direction:** Soft watercolor on paper.\n\n"
        + "**Linework:** Thin ink outlines.\n\n"
        + "**Composition:** Single character, plain background.";

    public static readonly DateTimeOffset PublishedAt = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    public static readonly Sha256Hash SomeHash = Sha256Hash.OfText("image bytes");

    public static StyleProfileContent Content() =>
        new(
            OriginalPrompt,
            [
                new StyleSection("Art direction", "Soft watercolor on paper."),
                new StyleSection("Linework", "Thin ink outlines."),
            ],
            [new PaletteColor("Ochre", hex: null), new PaletteColor("Slate blue", hex: null), new PaletteColor("Rust", hex: null)]);

    public static StyleProfile PublishedProfile()
    {
        var profile = StyleProfile.Create(ProjectId.New(), new Slug("watercolor-1996"), "Watercolor 1996");
        profile.PublishVersion(1, Content(), PublishedAt);
        return profile;
    }

    public static AssetSubject Subject(params string[] colors) =>
        new("A wandering swordsman", colors, personality: "Calm", distinctiveFeatures: null);

    public static AssetDefinition Character(StyleProfile profile, AssetSubject subject) =>
        AssetDefinition.Create(
            profile.ProjectId,
            profile.Id,
            new Slug("swordsman"),
            "Swordsman",
            AssetCategory.Character,
            subject);

    public static RecipeDefinition CharacterConcept(int styleProfileVersion = 1) =>
        new(
            new Slug("character.concept"),
            Version: 1,
            AssetCategory.Character,
            new Slug("watercolor-1996"),
            styleProfileVersion,
            CandidateCount: 3,
            SubjectDefaults: [new StyleSection("Character design", "Full body.")],
            ProductionConstraints: [new StyleSection("Composition", "Single character, plain background.")],
            FinalRequest: "Create an original illustration.");

    public static ReferenceImage ApprovedOriginal(StyleProfileId profileId, string relativePath, int generation)
    {
        var image = ReferenceImage.Candidate(profileId, relativePath, SomeHash, generation);
        image.Approve(new DateOnly(2026, 11, 30));
        return image;
    }
}

using GameForge.Core.Common;
using GameForge.Core.Projects;
using GameForge.Core.Recipes;
using GameForge.Core.References;
using GameForge.Core.Styles;
using GameForge.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameForge.Infrastructure.ArtDirection;

public sealed record ProjectTarget(string Name, Slug Slug);

public sealed record ArtDirectionImportResult(
    int ProjectsAdded,
    int StyleVersionsAdded,
    int ReferencesAdded,
    int ReferencesApproved,
    int RecipesAdded,
    IReadOnlyList<string> Conflicts)
{
    public bool Succeeded => Conflicts.Count == 0;
}

public sealed class ArtDirectionImporter(GameForgeDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<ArtDirectionImportResult> ImportAsync(
        ProjectTarget target,
        ArtDirectionPackage package,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var conflicts = new List<string>();
        var tally = new ImportTally();

        var project = await FindOrAddProjectAsync(target, now, tally, cancellationToken);
        var profile = await FindOrAddProfileAsync(project.Id, package, cancellationToken);

        PublishVersionIfMissing(profile, package, now, tally, conflicts);
        await SyncReferencesAsync(profile.Id, package.References, tally, conflicts, cancellationToken);
        await AddMissingRecipesAsync(package.Recipes, tally, cancellationToken);

        if (conflicts.Count == 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return new ArtDirectionImportResult(
            tally.Projects,
            tally.StyleVersions,
            tally.References,
            tally.Approvals,
            tally.Recipes,
            conflicts);
    }

    private async Task<Project> FindOrAddProjectAsync(
        ProjectTarget target,
        DateTimeOffset now,
        ImportTally tally,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.Projects.SingleOrDefaultAsync(
            project => project.Slug == target.Slug,
            cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var project = Project.Create(target.Name, target.Slug, now);
        dbContext.Projects.Add(project);
        tally.Projects++;
        return project;
    }

    private async Task<StyleProfile> FindOrAddProfileAsync(
        ProjectId projectId,
        ArtDirectionPackage package,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.StyleProfiles.SingleOrDefaultAsync(
            profile => profile.ProjectId == projectId && profile.Key == package.Key,
            cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var profile = StyleProfile.Create(projectId, package.Key, package.Name);
        dbContext.StyleProfiles.Add(profile);
        return profile;
    }

    private static void PublishVersionIfMissing(
        StyleProfile profile,
        ArtDirectionPackage package,
        DateTimeOffset now,
        ImportTally tally,
        List<string> conflicts)
    {
        var existing = profile.FindVersion(package.Version);
        var sourceSha256 = Sha256Hash.OfText(package.Content.OriginalPrompt);

        if (existing is not null)
        {
            if (existing.SourceSha256 != sourceSha256)
            {
                conflicts.Add(
                    $"Style profile '{package.Key}' version {package.Version} is stored with prompt {existing.SourceSha256}, "
                    + $"the files hold {sourceSha256}. A changed prompt needs a new version number.");
            }

            return;
        }

        if (package.Version != profile.Versions.Count + 1)
        {
            conflicts.Add(
                $"Style profile '{package.Key}' has {profile.Versions.Count} stored version(s); "
                + $"version {package.Version} cannot be published next.");
            return;
        }

        profile.PublishVersion(package.Version, package.Content, now);
        tally.StyleVersions++;
    }

    private async Task SyncReferencesAsync(
        StyleProfileId profileId,
        IReadOnlyList<ReferenceEntry> entries,
        ImportTally tally,
        List<string> conflicts,
        CancellationToken cancellationToken)
    {
        var stored = await dbContext.ReferenceImages
            .Where(image => image.StyleProfileId == profileId)
            .ToDictionaryAsync(image => image.RelativePath, StringComparer.Ordinal, cancellationToken);

        foreach (var entry in entries)
        {
            if (!stored.TryGetValue(entry.RelativePath, out var image))
            {
                dbContext.ReferenceImages.Add(CreateReference(profileId, entry));
                tally.References++;
                continue;
            }

            if (image.Sha256 != entry.Sha256)
            {
                conflicts.Add(
                    $"Reference '{entry.RelativePath}' is stored with hash {image.Sha256}, the manifest says {entry.Sha256}.");
                continue;
            }

            if (image.Kind == ReferenceKind.Candidate && entry.Kind == ReferenceKind.ApprovedOriginal)
            {
                image.Approve(ApprovalDate(entry));
                tally.Approvals++;
            }
        }
    }

    private async Task AddMissingRecipesAsync(
        IReadOnlyList<RecipeDefinition> definitions,
        ImportTally tally,
        CancellationToken cancellationToken)
    {
        foreach (var definition in definitions)
        {
            var exists = await dbContext.GenerationRecipes.AnyAsync(
                recipe => recipe.Key == definition.Key && recipe.Version == definition.Version,
                cancellationToken);

            if (exists)
            {
                continue;
            }

            dbContext.GenerationRecipes.Add(GenerationRecipe.Define(definition));
            tally.Recipes++;
        }
    }

    private static ReferenceImage CreateReference(StyleProfileId profileId, ReferenceEntry entry)
    {
        if (entry.Kind == ReferenceKind.HistoricalBootstrap)
        {
            return ReferenceImage.HistoricalBootstrap(profileId, entry.RelativePath, entry.Sha256);
        }

        var image = ReferenceImage.Candidate(profileId, entry.RelativePath, entry.Sha256, entry.LibraryGeneration);

        if (entry.Kind == ReferenceKind.ApprovedOriginal)
        {
            image.Approve(ApprovalDate(entry));
        }

        return image;
    }

    private static DateOnly ApprovalDate(ReferenceEntry entry) =>
        entry.ApprovedOn ?? throw new InvalidOperationException(
            $"Reference '{entry.RelativePath}' is approved without a date; the loader should have rejected it.");

    private sealed class ImportTally
    {
        public int Projects { get; set; }

        public int StyleVersions { get; set; }

        public int References { get; set; }

        public int Approvals { get; set; }

        public int Recipes { get; set; }
    }
}

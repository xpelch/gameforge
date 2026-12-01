using System.Diagnostics;
using System.Globalization;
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
        var import = new ImportContext(timeProvider.GetUtcNow());

        ReportDuplicates(package, import);

        if (import.Conflicts.Count > 0)
        {
            return import.ToResult();
        }

        var project = await FindOrAddProjectAsync(target, import, cancellationToken);
        var profile = await FindOrAddProfileAsync(project.Id, package, cancellationToken);

        PublishVersionIfMissing(profile, package, import);
        await SyncReferencesAsync(profile.Id, package.References, import, cancellationToken);
        await AddMissingRecipesAsync(package.Recipes, import, cancellationToken);

        if (import.Conflicts.Count == 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return import.ToResult();
    }

    private static void ReportDuplicates(ArtDirectionPackage package, ImportContext import)
    {
        var duplicatePaths = package.References
            .GroupBy(entry => entry.RelativePath, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        foreach (var path in duplicatePaths)
        {
            import.Conflicts.Add($"Reference '{path}' is listed more than once in the manifest.");
        }

        var duplicateRecipes = package.Recipes
            .GroupBy(definition => (definition.Key, definition.Version))
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        foreach (var (key, version) in duplicateRecipes)
        {
            import.Conflicts.Add($"Recipe '{key}' version {version} is defined more than once.");
        }
    }

    private async Task<Project> FindOrAddProjectAsync(
        ProjectTarget target,
        ImportContext import,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.Projects.SingleOrDefaultAsync(
            project => project.Slug == target.Slug,
            cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var project = Project.Create(target.Name, target.Slug, import.Now);
        dbContext.Projects.Add(project);
        import.ProjectsAdded++;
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
        ImportContext import)
    {
        var publication = profile.TryPublishVersion(package.Version, package.Content, import.Now);

        switch (publication)
        {
            case VersionPublication.Published:
                import.StyleVersionsAdded++;
                break;
            case VersionPublication.AlreadyStored:
                break;
            case VersionPublication.ContentConflict:
                import.Conflicts.Add(
                    $"Style profile '{package.Key}' version {package.Version} is stored with other content than the files hold. "
                    + "A changed prompt, section list or palette needs a new version number.");
                break;
            case VersionPublication.OutOfSequence:
                import.Conflicts.Add(
                    $"Style profile '{package.Key}' can publish version {profile.NextVersionNumber} next, "
                    + $"not version {package.Version}.");
                break;
            default:
                throw new UnreachableException($"Unknown version publication {publication}.");
        }
    }

    private async Task SyncReferencesAsync(
        StyleProfileId profileId,
        IReadOnlyList<ReferenceEntry> entries,
        ImportContext import,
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
                import.ReferencesAdded++;
                continue;
            }

            SyncStoredReference(image, entry, import);
        }
    }

    private static void SyncStoredReference(ReferenceImage image, ReferenceEntry entry, ImportContext import)
    {
        if (image.Sha256 != entry.Sha256)
        {
            import.Conflicts.Add(
                $"Reference '{entry.RelativePath}' is stored with hash {image.Sha256}, the manifest says {entry.Sha256}.");
            return;
        }

        var reconciliation = image.Reconcile(entry.Kind, entry.LibraryGeneration, entry.ApprovedOn);

        switch (reconciliation)
        {
            case ReferenceReconciliation.Unchanged:
                break;
            case ReferenceReconciliation.Approved:
                import.ReferencesApproved++;
                break;
            case ReferenceReconciliation.Conflict:
                import.Conflicts.Add(
                    $"Reference '{entry.RelativePath}' is stored as {image.Kind} generation {image.LibraryGeneration} "
                    + $"approved on {DescribeApproval(image.ApprovedOn)}; the manifest says {entry.Kind} "
                    + $"generation {entry.LibraryGeneration} approved on {DescribeApproval(entry.ApprovedOn)}.");
                break;
            default:
                throw new UnreachableException($"Unknown reference reconciliation {reconciliation}.");
        }
    }

    private static string DescribeApproval(DateOnly? approvedOn) =>
        approvedOn?.ToString("O", CultureInfo.InvariantCulture) ?? "never";

    private async Task AddMissingRecipesAsync(
        IReadOnlyList<RecipeDefinition> definitions,
        ImportContext import,
        CancellationToken cancellationToken)
    {
        foreach (var definition in definitions)
        {
            var existing = await dbContext.GenerationRecipes.FirstOrDefaultAsync(
                recipe => recipe.Key == definition.Key && recipe.Version == definition.Version,
                cancellationToken);

            if (existing is null)
            {
                dbContext.GenerationRecipes.Add(GenerationRecipe.Define(definition));
                import.RecipesAdded++;
                continue;
            }

            if (!existing.IsDefinedBy(definition))
            {
                import.Conflicts.Add(
                    $"Recipe '{definition.Key}' version {definition.Version} is stored with other content than the files hold. "
                    + "A changed recipe needs a new version number.");
            }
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

    private sealed class ImportContext(DateTimeOffset now)
    {
        public DateTimeOffset Now { get; } = now;

        public List<string> Conflicts { get; } = [];

        public int ProjectsAdded { get; set; }

        public int StyleVersionsAdded { get; set; }

        public int ReferencesAdded { get; set; }

        public int ReferencesApproved { get; set; }

        public int RecipesAdded { get; set; }

        public ArtDirectionImportResult ToResult() =>
            new(ProjectsAdded, StyleVersionsAdded, ReferencesAdded, ReferencesApproved, RecipesAdded, Conflicts);
    }
}

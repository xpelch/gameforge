using System.Text.Json;
using GameForge.Core.Assets;
using GameForge.Core.Common;
using GameForge.Core.Recipes;
using GameForge.Core.References;
using GameForge.Core.Styles;

namespace GameForge.Infrastructure.ArtDirection;

public sealed record ReferenceEntry(
    string RelativePath,
    ReferenceKind Kind,
    int LibraryGeneration,
    Sha256Hash Sha256,
    DateOnly? ApprovedOn,
    bool IsPresentLocally);

public sealed record ArtDirectionPackage(
    Slug Key,
    string Name,
    int Version,
    StyleProfileContent Content,
    IReadOnlyList<ReferenceEntry> References,
    IReadOnlyList<RecipeDefinition> Recipes);

public sealed record ArtDirectionLoadResult(ArtDirectionPackage? Package, IReadOnlyList<string> Errors)
{
    public bool IsValid => Package is not null && Errors.Count == 0;
}

public static class ArtDirectionLoader
{
    public const string StyleProfileFileName = "style-profile.json";
    public const string ReferencesFolder = "references";
    public const string RecipesFolder = "recipes";

    private const string HistoricalKind = "historical";
    private const string CandidateKind = "candidate";
    private const string ApprovedKind = "approved";
    private const string RecipeFilePattern = "*.json";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static async Task<ArtDirectionLoadResult> LoadAsync(
        string directory,
        CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        var profile = await ReadJsonAsync<StyleProfileFile>(directory, StyleProfileFileName, errors, cancellationToken);

        if (profile is null)
        {
            return new ArtDirectionLoadResult(null, errors);
        }

        var prompt = await ReadPromptAsync(directory, profile.Source, errors, cancellationToken);
        var palette = await ReadPaletteAsync(directory, profile.Palette, errors, cancellationToken);
        var references = await ReadReferencesAsync(directory, profile.References, errors, cancellationToken);

        if (prompt is null || palette is null || references is null)
        {
            return new ArtDirectionLoadResult(null, errors);
        }

        var content = BuildContent(profile, prompt, palette, errors);
        var key = ParseSlug(profile.Key, StyleProfileFileName, errors);

        if (content is null || key is null || string.IsNullOrWhiteSpace(profile.Name))
        {
            errors.Add($"{StyleProfileFileName}: key, name and permanent sections are required.");
            return new ArtDirectionLoadResult(null, errors);
        }

        var recipes = await ReadRecipesAsync(directory, prompt, errors, cancellationToken);
        var package = new ArtDirectionPackage(key, profile.Name, profile.Version, content, references, recipes);

        return new ArtDirectionLoadResult(package, errors);
    }

    private static async Task<OriginalPrompt?> ReadPromptAsync(
        string directory,
        PromptSourceFile? source,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        if (source?.Path is null || source.Section is null || source.Sha256 is null)
        {
            errors.Add($"{StyleProfileFileName}: source needs path, section and sha256.");
            return null;
        }

        var markdown = await ReadTextAsync(directory, source.Path, errors, cancellationToken);

        if (markdown is null)
        {
            return null;
        }

        var prompt = OriginalPromptParser.Parse(markdown, source.Section);

        if (prompt is null)
        {
            errors.Add($"{source.Path}: no blockquote under '## {source.Section}'.");
            return null;
        }

        if (prompt.Sha256.Value != source.Sha256)
        {
            errors.Add(
                $"{source.Path}: the original prompt hashes to {prompt.Sha256}, not {source.Sha256}. "
                + "A prompt edit is a new style profile version.");
            return null;
        }

        return prompt;
    }

    private static async Task<IReadOnlyList<PaletteColor>?> ReadPaletteAsync(
        string directory,
        string? fileName,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        if (fileName is null)
        {
            errors.Add($"{StyleProfileFileName}: palette file is required.");
            return null;
        }

        var palette = await ReadJsonAsync<PaletteFile>(directory, fileName, errors, cancellationToken);

        if (palette?.Colors is null)
        {
            return null;
        }

        return Collect(palette.Colors, color => new PaletteColor(color.Name ?? "", color.Hex), fileName, errors);
    }

    private static async Task<IReadOnlyList<ReferenceEntry>?> ReadReferencesAsync(
        string directory,
        string? manifestPath,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        if (manifestPath is null)
        {
            errors.Add($"{StyleProfileFileName}: references manifest is required.");
            return null;
        }

        var manifest = await ReadJsonAsync<ReferenceManifestFile>(directory, manifestPath, errors, cancellationToken);

        if (manifest?.Images is null)
        {
            return null;
        }

        var libraryDirectory = Path.GetDirectoryName(Path.Combine(directory, manifestPath)) ?? directory;
        var entries = new List<ReferenceEntry>();

        foreach (var image in manifest.Images)
        {
            var entry = await ReadReferenceEntryAsync(libraryDirectory, manifestPath, image, errors, cancellationToken);

            if (entry is not null)
            {
                entries.Add(entry);
            }
        }

        return entries;
    }

    private static async Task<ReferenceEntry?> ReadReferenceEntryAsync(
        string libraryDirectory,
        string manifestPath,
        ReferenceEntryFile image,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        var kind = ParseKind(image.Kind);

        if (image.File is null || image.Sha256 is null || kind is null)
        {
            errors.Add($"{manifestPath}: every image needs file, sha256 and kind {HistoricalKind}, {CandidateKind} or {ApprovedKind}.");
            return null;
        }

        if ((kind == ReferenceKind.ApprovedOriginal) != image.ApprovedOn.HasValue)
        {
            errors.Add($"{manifestPath}: '{image.File}' needs approvedOn exactly when its kind is {ApprovedKind}.");
            return null;
        }

        var declared = new Sha256Hash(image.Sha256);
        var path = Path.Combine(libraryDirectory, image.File);

        if (!File.Exists(path))
        {
            if (kind != ReferenceKind.HistoricalBootstrap)
            {
                errors.Add($"{manifestPath}: '{image.File}' is missing; only historical references stay local-only.");
            }

            return new ReferenceEntry(image.File, kind.Value, image.Generation, declared, image.ApprovedOn, IsPresentLocally: false);
        }

        var actual = Sha256Hash.Of(await File.ReadAllBytesAsync(path, cancellationToken));

        if (actual != declared)
        {
            errors.Add($"{manifestPath}: '{image.File}' hashes to {actual}, not {declared}.");
        }

        return new ReferenceEntry(image.File, kind.Value, image.Generation, declared, image.ApprovedOn, IsPresentLocally: true);
    }

    private static async Task<IReadOnlyList<RecipeDefinition>> ReadRecipesAsync(
        string directory,
        OriginalPrompt prompt,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        var recipesDirectory = Path.Combine(directory, RecipesFolder);

        if (!Directory.Exists(recipesDirectory))
        {
            return [];
        }

        var recipes = new List<RecipeDefinition>();

        foreach (var path in Directory.EnumerateFiles(recipesDirectory, RecipeFilePattern).Order(StringComparer.Ordinal))
        {
            var fileName = Path.Combine(RecipesFolder, Path.GetFileName(path));
            var recipe = await ReadJsonAsync<RecipeFile>(directory, fileName, errors, cancellationToken);
            var definition = recipe is null ? null : BuildRecipe(recipe, fileName, prompt, errors);

            if (definition is not null)
            {
                recipes.Add(definition);
            }
        }

        return recipes;
    }

    private static RecipeDefinition? BuildRecipe(
        RecipeFile recipe,
        string fileName,
        OriginalPrompt prompt,
        List<string> errors)
    {
        var key = ParseSlug(recipe.Key, fileName, errors);
        var styleKey = ParseSlug(recipe.StyleProfile?.Key, fileName, errors);
        var subjectDefaults = ResolveSections(recipe.SubjectDefaults, prompt, fileName, errors);
        var constraints = ResolveSections(recipe.ProductionConstraints, prompt, fileName, errors);
        var finalRequest = ResolveFinalRequest(recipe.FinalRequest, prompt, fileName, errors);

        if (!Enum.TryParse<AssetCategory>(recipe.AssetCategory, ignoreCase: true, out var category))
        {
            errors.Add($"{fileName}: '{recipe.AssetCategory}' is not an asset category.");
            return null;
        }

        if (key is null || styleKey is null || recipe.StyleProfile is null
            || subjectDefaults is null || constraints is null || finalRequest is null)
        {
            return null;
        }

        return new RecipeDefinition(
            key,
            recipe.Version,
            category,
            styleKey,
            recipe.StyleProfile.Version,
            recipe.CandidateCount,
            subjectDefaults,
            constraints,
            finalRequest);
    }

    private static string? ResolveFinalRequest(
        string? reference,
        OriginalPrompt prompt,
        string fileName,
        List<string> errors)
    {
        if (string.Equals(reference, OriginalPromptParser.OpeningName, StringComparison.Ordinal))
        {
            return prompt.Opening;
        }

        var section = reference is null ? null : prompt.FindSection(reference);

        if (section is null)
        {
            errors.Add($"{fileName}: final request '{reference}' is neither {OriginalPromptParser.OpeningName} nor a prompt section.");
        }

        return section?.Text;
    }

    private static StyleProfileContent? BuildContent(
        StyleProfileFile profile,
        OriginalPrompt prompt,
        IReadOnlyList<PaletteColor> palette,
        List<string> errors)
    {
        var sections = ResolveSections(profile.PermanentSections, prompt, StyleProfileFileName, errors);

        if (sections is null)
        {
            return null;
        }

        try
        {
            return new StyleProfileContent(prompt.Text, sections, palette);
        }
        catch (ArgumentException exception)
        {
            errors.Add($"{StyleProfileFileName}: {exception.Message}");
            return null;
        }
    }

    private static IReadOnlyList<StyleSection>? ResolveSections(
        IReadOnlyList<string>? headings,
        OriginalPrompt prompt,
        string fileName,
        List<string> errors)
    {
        if (headings is null)
        {
            errors.Add($"{fileName}: a section list is missing.");
            return null;
        }

        var unknown = headings.Where(heading => prompt.FindSection(heading) is null).ToList();

        if (unknown.Count > 0)
        {
            errors.Add($"{fileName}: no prompt section named {string.Join(", ", unknown.Select(heading => $"'{heading}'"))}.");
            return null;
        }

        return [.. headings.Select(heading => prompt.FindSection(heading)).OfType<StyleSection>()];
    }

    private static ReferenceKind? ParseKind(string? kind) =>
        kind switch
        {
            HistoricalKind => ReferenceKind.HistoricalBootstrap,
            CandidateKind => ReferenceKind.Candidate,
            ApprovedKind => ReferenceKind.ApprovedOriginal,
            _ => null,
        };

    private static Slug? ParseSlug(string? value, string fileName, List<string> errors)
    {
        try
        {
            return new Slug(value ?? "");
        }
        catch (ArgumentException exception)
        {
            errors.Add($"{fileName}: {exception.Message}");
            return null;
        }
    }

    private static List<TValue>? Collect<TSource, TValue>(
        IEnumerable<TSource> sources,
        Func<TSource, TValue> build,
        string fileName,
        List<string> errors)
    {
        var values = new List<TValue>();

        foreach (var source in sources)
        {
            try
            {
                values.Add(build(source));
            }
            catch (ArgumentException exception)
            {
                errors.Add($"{fileName}: {exception.Message}");
                return null;
            }
        }

        return values;
    }

    private static async Task<TValue?> ReadJsonAsync<TValue>(
        string directory,
        string relativePath,
        List<string> errors,
        CancellationToken cancellationToken)
        where TValue : class
    {
        var text = await ReadTextAsync(directory, relativePath, errors, cancellationToken);

        if (text is null)
        {
            return null;
        }

        try
        {
            var value = JsonSerializer.Deserialize<TValue>(text, SerializerOptions);

            if (value is null)
            {
                errors.Add($"{relativePath}: empty document.");
            }

            return value;
        }
        catch (JsonException exception)
        {
            errors.Add($"{relativePath}: {exception.Message}");
            return null;
        }
    }

    private static async Task<string?> ReadTextAsync(
        string directory,
        string relativePath,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        var path = Path.Combine(directory, relativePath);

        if (!File.Exists(path))
        {
            errors.Add($"{relativePath}: file not found.");
            return null;
        }

        return await File.ReadAllTextAsync(path, cancellationToken);
    }
}

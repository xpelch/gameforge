using System.Diagnostics.CodeAnalysis;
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
        var run = new LoadRun(directory);
        var package = await run.ReadPackageAsync(cancellationToken);

        return new ArtDirectionLoadResult(package, run.Errors);
    }

    private static ReferenceKind? ParseKind(string? kind) =>
        kind switch
        {
            HistoricalKind => ReferenceKind.HistoricalBootstrap,
            CandidateKind => ReferenceKind.Candidate,
            ApprovedKind => ReferenceKind.ApprovedOriginal,
            _ => null,
        };

    private sealed class LoadRun(string directory)
    {
        public List<string> Errors { get; } = [];

        public async Task<ArtDirectionPackage?> ReadPackageAsync(CancellationToken cancellationToken)
        {
            var profile = await ReadJsonAsync<StyleProfileFile>(StyleProfileFileName, cancellationToken);

            if (profile is null)
            {
                return null;
            }

            var prompt = await ReadPromptAsync(profile.Source, cancellationToken);
            var palette = await ReadPaletteAsync(profile.Palette, cancellationToken);
            var references = await ReadReferencesAsync(profile.References, cancellationToken);

            if (prompt is null || palette is null || references is null)
            {
                return null;
            }

            var content = BuildContent(profile, prompt, palette);
            var key = ParseSlug(profile.Key, StyleProfileFileName);

            if (content is null || key is null || string.IsNullOrWhiteSpace(profile.Name))
            {
                Errors.Add($"{StyleProfileFileName}: key, name and permanent sections are required.");
                return null;
            }

            var recipes = await ReadRecipesAsync(prompt, cancellationToken);

            return new ArtDirectionPackage(key, profile.Name, profile.Version, content, references, recipes);
        }

        private async Task<OriginalPrompt?> ReadPromptAsync(
            PromptSourceFile? source,
            CancellationToken cancellationToken)
        {
            if (source?.Path is null || source.Section is null || source.Sha256 is null)
            {
                Errors.Add($"{StyleProfileFileName}: source needs path, section and sha256.");
                return null;
            }

            var markdown = await ReadTextAsync(source.Path, cancellationToken);

            if (markdown is null)
            {
                return null;
            }

            var prompt = OriginalPromptParser.Parse(markdown, source.Section);

            if (prompt is null)
            {
                Errors.Add($"{source.Path}: no blockquote under '## {source.Section}'.");
                return null;
            }

            if (prompt.Sha256.Value != source.Sha256)
            {
                Errors.Add(
                    $"{source.Path}: the original prompt hashes to {prompt.Sha256}, not {source.Sha256}. "
                    + "A prompt edit is a new style profile version.");
                return null;
            }

            return prompt;
        }

        private async Task<IReadOnlyList<PaletteColor>?> ReadPaletteAsync(
            string? fileName,
            CancellationToken cancellationToken)
        {
            if (fileName is null)
            {
                Errors.Add($"{StyleProfileFileName}: palette file is required.");
                return null;
            }

            var palette = await ReadJsonAsync<PaletteFile>(fileName, cancellationToken);

            if (palette?.Colors is null)
            {
                return null;
            }

            var colors = new List<PaletteColor>();

            foreach (var color in palette.Colors)
            {
                if (!TryBuild(fileName, () => new PaletteColor(color.Name ?? "", color.Hex), out var paletteColor))
                {
                    return null;
                }

                colors.Add(paletteColor);
            }

            return colors;
        }

        private async Task<IReadOnlyList<ReferenceEntry>?> ReadReferencesAsync(
            string? manifestPath,
            CancellationToken cancellationToken)
        {
            if (manifestPath is null)
            {
                Errors.Add($"{StyleProfileFileName}: references manifest is required.");
                return null;
            }

            var manifest = await ReadJsonAsync<ReferenceManifestFile>(manifestPath, cancellationToken);

            if (manifest?.Images is null)
            {
                return null;
            }

            var libraryDirectory = Path.GetDirectoryName(Path.Combine(directory, manifestPath)) ?? directory;
            var entries = new List<ReferenceEntry>();

            foreach (var image in manifest.Images)
            {
                var entry = await ReadReferenceEntryAsync(manifestPath, libraryDirectory, image, cancellationToken);

                if (entry is not null)
                {
                    entries.Add(entry);
                }
            }

            return entries;
        }

        private async Task<ReferenceEntry?> ReadReferenceEntryAsync(
            string manifestPath,
            string libraryDirectory,
            ReferenceEntryFile image,
            CancellationToken cancellationToken)
        {
            var kind = ParseKind(image.Kind);

            if (image.File is null || image.Sha256 is null || kind is null)
            {
                Errors.Add($"{manifestPath}: every image needs file, sha256 and kind {HistoricalKind}, {CandidateKind} or {ApprovedKind}.");
                return null;
            }

            if ((kind == ReferenceKind.ApprovedOriginal) != image.ApprovedOn.HasValue)
            {
                Errors.Add($"{manifestPath}: '{image.File}' needs approvedOn exactly when its kind is {ApprovedKind}.");
                return null;
            }

            var source = $"{manifestPath} '{image.File}'";

            if (!TryBuild(source, () => new Sha256Hash(image.Sha256), out var declared)
                || !TryBuild(source, () => ReferenceImage.ValidatedPath(image.File), out _)
                || !TryBuild(source, () => ReferenceImage.ValidatedGeneration(kind.Value, image.Generation), out _))
            {
                return null;
            }

            var path = Path.Combine(libraryDirectory, image.File);

            if (!File.Exists(path))
            {
                if (kind != ReferenceKind.HistoricalBootstrap)
                {
                    Errors.Add($"{manifestPath}: '{image.File}' is missing; only historical references stay local-only.");
                }

                return new ReferenceEntry(image.File, kind.Value, image.Generation, declared, image.ApprovedOn, IsPresentLocally: false);
            }

            var actual = Sha256Hash.Of(await File.ReadAllBytesAsync(path, cancellationToken));

            if (actual != declared)
            {
                Errors.Add($"{manifestPath}: '{image.File}' hashes to {actual}, not {declared}.");
            }

            return new ReferenceEntry(image.File, kind.Value, image.Generation, declared, image.ApprovedOn, IsPresentLocally: true);
        }

        private async Task<IReadOnlyList<RecipeDefinition>> ReadRecipesAsync(
            OriginalPrompt prompt,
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
                var recipe = await ReadJsonAsync<RecipeFile>(fileName, cancellationToken);
                var definition = recipe is null ? null : BuildRecipe(recipe, fileName, prompt);

                if (definition is not null)
                {
                    recipes.Add(definition);
                }
            }

            return recipes;
        }

        private RecipeDefinition? BuildRecipe(
            RecipeFile recipe,
            string fileName,
            OriginalPrompt prompt)
        {
            var key = ParseSlug(recipe.Key, fileName);
            var styleKey = ParseSlug(recipe.StyleProfile?.Key, fileName);
            var subjectDefaults = ResolveSections(recipe.SubjectDefaults, prompt, fileName);
            var constraints = ResolveSections(recipe.ProductionConstraints, prompt, fileName);
            var finalRequest = ResolveFinalRequest(recipe.FinalRequest, prompt, fileName);

            if (!Enum.TryParse<AssetCategory>(recipe.AssetCategory, ignoreCase: true, out var category))
            {
                Errors.Add($"{fileName}: '{recipe.AssetCategory}' is not an asset category.");
                return null;
            }

            if (key is null || styleKey is null || recipe.StyleProfile is null
                || subjectDefaults is null || constraints is null || finalRequest is null)
            {
                return null;
            }

            var definition = new RecipeDefinition(
                key,
                recipe.Version,
                category,
                styleKey,
                recipe.StyleProfile.Version,
                recipe.CandidateCount,
                subjectDefaults,
                constraints,
                finalRequest);

            var isValid = TryBuild(
                fileName,
                () =>
                {
                    GenerationRecipe.Validate(definition);
                    return definition;
                },
                out var validated);

            return isValid ? validated : null;
        }

        private string? ResolveFinalRequest(
            string? reference,
            OriginalPrompt prompt,
            string fileName)
        {
            if (string.Equals(reference, OriginalPromptParser.OpeningName, StringComparison.Ordinal))
            {
                return prompt.Opening;
            }

            var section = reference is null ? null : prompt.FindSection(reference);

            if (section is null)
            {
                Errors.Add($"{fileName}: final request '{reference}' is neither {OriginalPromptParser.OpeningName} nor a prompt section.");
            }

            return section?.Text;
        }

        private StyleProfileContent? BuildContent(
            StyleProfileFile profile,
            OriginalPrompt prompt,
            IReadOnlyList<PaletteColor> palette)
        {
            var sections = ResolveSections(profile.PermanentSections, prompt, StyleProfileFileName);

            if (sections is null)
            {
                return null;
            }

            return TryBuild(StyleProfileFileName, () => new StyleProfileContent(prompt.Text, sections, palette), out var content)
                ? content
                : null;
        }

        private IReadOnlyList<StyleSection>? ResolveSections(
            IReadOnlyList<string>? headings,
            OriginalPrompt prompt,
            string fileName)
        {
            if (headings is null)
            {
                Errors.Add($"{fileName}: a section list is missing.");
                return null;
            }

            var unknown = headings.Where(heading => prompt.FindSection(heading) is null).ToList();

            if (unknown.Count > 0)
            {
                Errors.Add($"{fileName}: no prompt section named {string.Join(", ", unknown.Select(heading => $"'{heading}'"))}.");
                return null;
            }

            return [.. headings.Select(heading => prompt.FindSection(heading)).OfType<StyleSection>()];
        }

        private Slug? ParseSlug(string? value, string fileName) =>
            TryBuild(fileName, () => new Slug(value ?? ""), out var slug) ? slug : null;

        private bool TryBuild<TValue>(
            string source,
            Func<TValue> build,
            [MaybeNullWhen(false)] out TValue value)
        {
            try
            {
                value = build();
                return true;
            }
            catch (ArgumentException exception)
            {
                Errors.Add($"{source}: {exception.Message}");
                value = default;
                return false;
            }
        }

        private async Task<TValue?> ReadJsonAsync<TValue>(
            string relativePath,
            CancellationToken cancellationToken)
            where TValue : class
        {
            var text = await ReadTextAsync(relativePath, cancellationToken);

            if (text is null)
            {
                return null;
            }

            try
            {
                var value = JsonSerializer.Deserialize<TValue>(text, SerializerOptions);

                if (value is null)
                {
                    Errors.Add($"{relativePath}: empty document.");
                }

                return value;
            }
            catch (JsonException exception)
            {
                Errors.Add($"{relativePath}: {exception.Message}");
                return null;
            }
        }

        private async Task<string?> ReadTextAsync(
            string relativePath,
            CancellationToken cancellationToken)
        {
            var path = Path.Combine(directory, relativePath);

            if (!File.Exists(path))
            {
                Errors.Add($"{relativePath}: file not found.");
                return null;
            }

            return await File.ReadAllTextAsync(path, cancellationToken);
        }
    }
}

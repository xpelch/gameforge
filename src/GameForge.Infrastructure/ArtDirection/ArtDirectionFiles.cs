namespace GameForge.Infrastructure.ArtDirection;

internal sealed record StyleProfileFile(
    string? Key,
    string? Name,
    int Version,
    PromptSourceFile? Source,
    IReadOnlyList<string>? PermanentSections,
    string? Palette,
    string? References);

internal sealed record PromptSourceFile(string? Path, string? Section, string? Sha256);

internal sealed record PaletteFile(int Version, IReadOnlyList<PaletteColorFile>? Colors);

internal sealed record PaletteColorFile(string? Name, string? Hex);

internal sealed record ReferenceManifestFile(int Version, IReadOnlyList<ReferenceEntryFile>? Images);

internal sealed record ReferenceEntryFile(
    string? File,
    string? Kind,
    int Generation,
    string? Sha256,
    DateOnly? ApprovedOn);

internal sealed record RecipeFile(
    string? Key,
    int Version,
    string? AssetCategory,
    RecipeStyleProfileFile? StyleProfile,
    int CandidateCount,
    IReadOnlyList<string>? SubjectDefaults,
    IReadOnlyList<string>? ProductionConstraints,
    string? FinalRequest);

internal sealed record RecipeStyleProfileFile(string? Key, int Version);

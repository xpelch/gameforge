using GameForge.Core.References;

namespace GameForge.Core.Recipes;

public enum CompositionErrorKind
{
    CategoryMismatch,
    StyleProfileMismatch,
    StyleProfileVersionMissing,
    ColorOutsidePalette,
    NoConditioningReferences,
}

public sealed record CompositionError(CompositionErrorKind Kind, string Detail);

public sealed record ResolvedPrompt(
    string Text,
    IReadOnlyList<ReferenceImageId> ReferenceImageIds,
    int CandidateCount);

public sealed record PromptComposition
{
    private PromptComposition(ResolvedPrompt? prompt, CompositionError? error)
    {
        Prompt = prompt;
        Error = error;
    }

    public ResolvedPrompt? Prompt { get; }

    public CompositionError? Error { get; }

    public static PromptComposition Composed(ResolvedPrompt prompt) => new(prompt, error: null);

    public static PromptComposition Rejected(CompositionErrorKind kind, string detail) =>
        new(prompt: null, new CompositionError(kind, detail));
}

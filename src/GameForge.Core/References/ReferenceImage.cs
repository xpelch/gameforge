using GameForge.Core.Common;
using GameForge.Core.Styles;

namespace GameForge.Core.References;

public readonly record struct ReferenceImageId(Guid Value)
{
    public static ReferenceImageId New() => new(Guid.CreateVersion7());
}

public enum ReferenceKind
{
    HistoricalBootstrap,
    Candidate,
    ApprovedOriginal,
}

public enum ReferenceReconciliation
{
    Unchanged,
    Approved,
    Conflict,
}

public sealed class ReferenceImage
{
    public const int BootstrapGeneration = 0;
    public const int FirstProductionGeneration = 1;

    private ReferenceImage(
        ReferenceImageId id,
        StyleProfileId styleProfileId,
        string relativePath,
        Sha256Hash sha256,
        ReferenceKind kind,
        int libraryGeneration,
        DateOnly? approvedOn)
    {
        Id = id;
        StyleProfileId = styleProfileId;
        RelativePath = relativePath;
        Sha256 = sha256;
        Kind = kind;
        LibraryGeneration = libraryGeneration;
        ApprovedOn = approvedOn;
    }

    public ReferenceImageId Id { get; private set; }

    public StyleProfileId StyleProfileId { get; private set; }

    public string RelativePath { get; private set; }

    public Sha256Hash Sha256 { get; private set; }

    public ReferenceKind Kind { get; private set; }

    public int LibraryGeneration { get; private set; }

    public DateOnly? ApprovedOn { get; private set; }

    public bool IsThirdParty => Kind == ReferenceKind.HistoricalBootstrap;

    public static ReferenceImage HistoricalBootstrap(
        StyleProfileId styleProfileId,
        string relativePath,
        Sha256Hash sha256) =>
        new(
            ReferenceImageId.New(),
            styleProfileId,
            ValidatedPath(relativePath),
            sha256,
            ReferenceKind.HistoricalBootstrap,
            BootstrapGeneration,
            approvedOn: null);

    public static ReferenceImage Candidate(
        StyleProfileId styleProfileId,
        string relativePath,
        Sha256Hash sha256,
        int libraryGeneration) =>
        new(
            ReferenceImageId.New(),
            styleProfileId,
            ValidatedPath(relativePath),
            sha256,
            ReferenceKind.Candidate,
            ValidatedGeneration(ReferenceKind.Candidate, libraryGeneration),
            approvedOn: null);

    public void Approve(DateOnly approvedOn)
    {
        if (Kind != ReferenceKind.Candidate)
        {
            throw new InvalidOperationException(
                $"Only a candidate can be approved; '{RelativePath}' is {Kind}.");
        }

        Kind = ReferenceKind.ApprovedOriginal;
        ApprovedOn = approvedOn;
    }

    public ReferenceReconciliation Reconcile(
        ReferenceKind kind,
        int libraryGeneration,
        DateOnly? approvedOn)
    {
        if (Kind == kind && LibraryGeneration == libraryGeneration && ApprovedOn == approvedOn)
        {
            return ReferenceReconciliation.Unchanged;
        }

        if (!IsApprovalOf(kind, libraryGeneration) || approvedOn is not { } approvalDate)
        {
            return ReferenceReconciliation.Conflict;
        }

        Approve(approvalDate);
        return ReferenceReconciliation.Approved;
    }

    public static bool BelongsToGeneration(ReferenceKind kind, int libraryGeneration) =>
        kind switch
        {
            ReferenceKind.HistoricalBootstrap => libraryGeneration == BootstrapGeneration,
            ReferenceKind.Candidate => libraryGeneration >= FirstProductionGeneration,
            ReferenceKind.ApprovedOriginal => libraryGeneration >= FirstProductionGeneration,
        };

    private bool IsApprovalOf(ReferenceKind kind, int libraryGeneration) =>
        Kind == ReferenceKind.Candidate
        && kind == ReferenceKind.ApprovedOriginal
        && LibraryGeneration == libraryGeneration;

    public static string ValidatedPath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        if (!IsLibraryPath(relativePath))
        {
            throw new ArgumentException(
                $"'{relativePath}' must be a relative path with '/' separators, inside the reference library.",
                nameof(relativePath));
        }

        return relativePath;
    }

    public static int ValidatedGeneration(ReferenceKind kind, int libraryGeneration)
    {
        if (!BelongsToGeneration(kind, libraryGeneration))
        {
            throw new ArgumentOutOfRangeException(
                nameof(libraryGeneration),
                libraryGeneration,
                $"{kind} at generation {libraryGeneration}; historical references are generation {BootstrapGeneration}, "
                + $"candidates and approved originals {FirstProductionGeneration} or later.");
        }

        return libraryGeneration;
    }

    private static bool IsLibraryPath(string relativePath) =>
        !Path.IsPathRooted(relativePath)
        && !relativePath.Contains('\\', StringComparison.Ordinal)
        && !relativePath.Split('/').Any(segment => segment is "" or "." or "..");
}

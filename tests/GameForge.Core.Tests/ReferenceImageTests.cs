using GameForge.Core.References;
using GameForge.Core.Styles;

namespace GameForge.Core.Tests;

public sealed class ReferenceImageTests
{
    private static readonly StyleProfileId ProfileId = StyleProfileId.New();

    [Fact]
    public void HistoricalBootstrap_ValidPath_IsThirdPartyGenerationZero()
    {
        var image = ReferenceImage.HistoricalBootstrap(ProfileId, "historical/gen0-historical-01.webp", DomainFixtures.SomeHash);

        Assert.Equal(ReferenceKind.HistoricalBootstrap, image.Kind);
        Assert.Equal(0, image.LibraryGeneration);
        Assert.True(image.IsThirdParty);
    }

    [Theory]
    [InlineData("/absolute.webp")]
    [InlineData("historical\\windows.webp")]
    [InlineData("../outside.webp")]
    [InlineData("historical//double.webp")]
    [InlineData("./here.webp")]
    public void Candidate_PathOutsideLibrary_Throws(string relativePath)
    {
        Assert.Throws<ArgumentException>(
            () => ReferenceImage.Candidate(ProfileId, relativePath, DomainFixtures.SomeHash, libraryGeneration: 1));
    }

    [Fact]
    public void Candidate_GenerationZero_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ReferenceImage.Candidate(ProfileId, "gen1-swordsman-01.webp", DomainFixtures.SomeHash, libraryGeneration: 0));
    }

    [Fact]
    public void Approve_Candidate_BecomesApprovedOriginal()
    {
        var image = ReferenceImage.Candidate(ProfileId, "gen1-swordsman-01.webp", DomainFixtures.SomeHash, libraryGeneration: 1);
        var approvedOn = new DateOnly(2026, 11, 30);

        image.Approve(approvedOn);

        Assert.Equal(ReferenceKind.ApprovedOriginal, image.Kind);
        Assert.Equal(approvedOn, image.ApprovedOn);
        Assert.False(image.IsThirdParty);
    }

    [Fact]
    public void Approve_HistoricalBootstrap_Throws()
    {
        var image = ReferenceImage.HistoricalBootstrap(ProfileId, "historical/gen0-historical-01.webp", DomainFixtures.SomeHash);

        Assert.Throws<InvalidOperationException>(() => image.Approve(new DateOnly(2026, 11, 30)));
    }

    [Fact]
    public void Approve_AlreadyApproved_Throws()
    {
        var image = DomainFixtures.ApprovedOriginal(ProfileId, "gen1-swordsman-01.webp", generation: 1);

        Assert.Throws<InvalidOperationException>(() => image.Approve(new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public void Reconcile_SameState_ReturnsUnchanged()
    {
        var image = ReferenceImage.Candidate(ProfileId, "gen1-swordsman-01.webp", DomainFixtures.SomeHash, libraryGeneration: 1);

        var reconciliation = image.Reconcile(ReferenceKind.Candidate, libraryGeneration: 1, approvedOn: null);

        Assert.Equal(ReferenceReconciliation.Unchanged, reconciliation);
    }

    [Fact]
    public void Reconcile_CandidateApprovedAtSameGeneration_ApprovesIt()
    {
        var image = ReferenceImage.Candidate(ProfileId, "gen1-swordsman-01.webp", DomainFixtures.SomeHash, libraryGeneration: 1);
        var approvedOn = new DateOnly(2026, 11, 30);

        var reconciliation = image.Reconcile(ReferenceKind.ApprovedOriginal, libraryGeneration: 1, approvedOn);

        Assert.Equal(ReferenceReconciliation.Approved, reconciliation);
        Assert.Equal(ReferenceKind.ApprovedOriginal, image.Kind);
        Assert.Equal(approvedOn, image.ApprovedOn);
    }

    public static TheoryData<ReferenceKind, int, DateOnly?> ConflictingStates =>
        new()
        {
            { ReferenceKind.ApprovedOriginal, 2, new DateOnly(2026, 11, 30) },
            { ReferenceKind.ApprovedOriginal, 1, null },
            { ReferenceKind.HistoricalBootstrap, 0, null },
        };

    [Theory]
    [MemberData(nameof(ConflictingStates))]
    public void Reconcile_CandidateRecordedOtherwise_ReturnsConflictAndKeepsCandidate(
        ReferenceKind kind,
        int libraryGeneration,
        DateOnly? approvedOn)
    {
        var image = ReferenceImage.Candidate(ProfileId, "gen1-swordsman-01.webp", DomainFixtures.SomeHash, libraryGeneration: 1);

        var reconciliation = image.Reconcile(kind, libraryGeneration, approvedOn);

        Assert.Equal(ReferenceReconciliation.Conflict, reconciliation);
        Assert.Equal(ReferenceKind.Candidate, image.Kind);
        Assert.Null(image.ApprovedOn);
    }

    [Fact]
    public void Reconcile_HistoricalRecordedAsApproved_ReturnsConflict()
    {
        var image = ReferenceImage.HistoricalBootstrap(ProfileId, "historical/gen0-historical-01.webp", DomainFixtures.SomeHash);

        var reconciliation = image.Reconcile(ReferenceKind.ApprovedOriginal, libraryGeneration: 0, new DateOnly(2026, 11, 30));

        Assert.Equal(ReferenceReconciliation.Conflict, reconciliation);
        Assert.Equal(ReferenceKind.HistoricalBootstrap, image.Kind);
    }

    [Theory]
    [InlineData(ReferenceKind.HistoricalBootstrap, 0, true)]
    [InlineData(ReferenceKind.HistoricalBootstrap, 1, false)]
    [InlineData(ReferenceKind.Candidate, 0, false)]
    [InlineData(ReferenceKind.Candidate, 1, true)]
    [InlineData(ReferenceKind.Candidate, 2, true)]
    [InlineData(ReferenceKind.ApprovedOriginal, 0, false)]
    [InlineData(ReferenceKind.ApprovedOriginal, 1, true)]
    public void BelongsToGeneration_KindAndGeneration_MatchesLibraryRule(
        ReferenceKind kind,
        int libraryGeneration,
        bool expected)
    {
        var belongs = ReferenceImage.BelongsToGeneration(kind, libraryGeneration);

        Assert.Equal(expected, belongs);
    }

    [Fact]
    public void ConditioningSelect_NoApprovedOriginal_ReturnsHistoricalOnly()
    {
        var historical = ReferenceImage.HistoricalBootstrap(ProfileId, "historical/gen0-historical-01.webp", DomainFixtures.SomeHash);
        var candidate = ReferenceImage.Candidate(ProfileId, "gen1-swordsman-01.webp", DomainFixtures.SomeHash, libraryGeneration: 1);

        var selected = ConditioningSet.Select([candidate, historical]);

        Assert.Equal([historical], selected);
    }

    [Fact]
    public void ConditioningSelect_WithApprovedOriginals_DropsHistoricalAndOrdersByGeneration()
    {
        var historical = ReferenceImage.HistoricalBootstrap(ProfileId, "historical/gen0-historical-01.webp", DomainFixtures.SomeHash);
        var secondGeneration = DomainFixtures.ApprovedOriginal(ProfileId, "gen2-knight-01.webp", generation: 2);
        var firstGenerationB = DomainFixtures.ApprovedOriginal(ProfileId, "gen1-swordsman-02.webp", generation: 1);
        var firstGenerationA = DomainFixtures.ApprovedOriginal(ProfileId, "gen1-swordsman-01.webp", generation: 1);

        var selected = ConditioningSet.Select([historical, secondGeneration, firstGenerationB, firstGenerationA]);

        Assert.Equal([firstGenerationA, firstGenerationB, secondGeneration], selected);
    }

    [Fact]
    public void ConditioningSelect_OnlyCandidates_ReturnsEmpty()
    {
        var candidate = ReferenceImage.Candidate(ProfileId, "gen1-swordsman-01.webp", DomainFixtures.SomeHash, libraryGeneration: 1);

        var selected = ConditioningSet.Select([candidate]);

        Assert.Empty(selected);
    }
}

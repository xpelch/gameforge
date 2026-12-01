using GameForge.Core.Common;
using GameForge.Core.Projects;

namespace GameForge.Core.Styles;

public readonly record struct StyleProfileId(Guid Value)
{
    public static StyleProfileId New() => new(Guid.CreateVersion7());
}

public enum VersionPublication
{
    Published,
    AlreadyStored,
    ContentConflict,
    OutOfSequence,
}

public sealed class StyleProfile
{
    private readonly List<StyleProfileVersion> _versions = [];

    private StyleProfile(StyleProfileId id, ProjectId projectId, Slug key, string name)
    {
        Id = id;
        ProjectId = projectId;
        Key = key;
        Name = name;
    }

    public StyleProfileId Id { get; private set; }

    public ProjectId ProjectId { get; private set; }

    public Slug Key { get; private set; }

    public string Name { get; private set; }

    public IReadOnlyList<StyleProfileVersion> Versions => _versions;

    public int NextVersionNumber => _versions.Count + 1;

    public static StyleProfile Create(ProjectId projectId, Slug key, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new StyleProfile(StyleProfileId.New(), projectId, key, name.Trim());
    }

    public StyleProfileVersion PublishVersion(
        int number,
        StyleProfileContent content,
        DateTimeOffset createdAt)
    {
        var publication = TryPublishVersion(number, content, createdAt);

        if (publication != VersionPublication.Published)
        {
            throw new ArgumentOutOfRangeException(
                nameof(number),
                number,
                $"Style profile '{Key}' expects version {NextVersionNumber}: versions are sequential and never replaced.");
        }

        return _versions[^1];
    }

    public VersionPublication TryPublishVersion(
        int number,
        StyleProfileContent content,
        DateTimeOffset createdAt)
    {
        var existing = FindVersion(number);

        if (existing is not null)
        {
            return existing.Holds(content) ? VersionPublication.AlreadyStored : VersionPublication.ContentConflict;
        }

        if (number != NextVersionNumber)
        {
            return VersionPublication.OutOfSequence;
        }

        _versions.Add(StyleProfileVersion.Publish(Id, number, content, createdAt));
        return VersionPublication.Published;
    }

    public StyleProfileVersion? FindVersion(int number) =>
        _versions.SingleOrDefault(version => version.Number == number);
}

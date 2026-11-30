using GameForge.Core.Common;

namespace GameForge.Core.Projects;

public readonly record struct ProjectId(Guid Value)
{
    public static ProjectId New() => new(Guid.CreateVersion7());
}

public sealed class Project
{
    private Project(ProjectId id, string name, Slug slug, DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        Slug = slug;
        CreatedAt = createdAt;
    }

    public ProjectId Id { get; private set; }

    public string Name { get; private set; }

    public Slug Slug { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Project Create(string name, Slug slug, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new Project(ProjectId.New(), name.Trim(), slug, createdAt);
    }
}

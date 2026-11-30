using GameForge.Core.Common;
using GameForge.Core.Projects;
using GameForge.Core.Styles;

namespace GameForge.Core.Assets;

public readonly record struct AssetDefinitionId(Guid Value)
{
    public static AssetDefinitionId New() => new(Guid.CreateVersion7());
}

public enum AssetCategory
{
    Character,
    Monster,
    Environment,
    Item,
    Effect,
    Ui,
}

public sealed class AssetDefinition
{
    private AssetDefinition(
        AssetDefinitionId id,
        ProjectId projectId,
        StyleProfileId styleProfileId,
        Slug key,
        string name,
        AssetCategory category,
        AssetSubject subject)
    {
        Id = id;
        ProjectId = projectId;
        StyleProfileId = styleProfileId;
        Key = key;
        Name = name;
        Category = category;
        Subject = subject;
    }

    public AssetDefinitionId Id { get; private set; }

    public ProjectId ProjectId { get; private set; }

    public StyleProfileId StyleProfileId { get; private set; }

    public Slug Key { get; private set; }

    public string Name { get; private set; }

    public AssetCategory Category { get; private set; }

    public AssetSubject Subject { get; private set; }

    public static AssetDefinition Create(
        ProjectId projectId,
        StyleProfileId styleProfileId,
        Slug key,
        string name,
        AssetCategory category,
        AssetSubject subject)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new AssetDefinition(
            AssetDefinitionId.New(),
            projectId,
            styleProfileId,
            key,
            name.Trim(),
            category,
            subject);
    }
}

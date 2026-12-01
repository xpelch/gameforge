using GameForge.Core.Assets;
using GameForge.Core.Common;
using GameForge.Core.Projects;

namespace GameForge.Core.Tests;

public sealed class NamedEntityTests
{
    [Fact]
    public void ProjectCreate_PaddedName_StoresItTrimmed()
    {
        var project = Project.Create("  Wandering Blades  ", new Slug("wandering-blades"), DomainFixtures.PublishedAt);

        Assert.Equal("Wandering Blades", project.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ProjectCreate_BlankName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => Project.Create(name, new Slug("wandering-blades"), DomainFixtures.PublishedAt));
    }

    [Fact]
    public void AssetDefinitionCreate_PaddedName_StoresItTrimmed()
    {
        var asset = CreateAsset("  Swordsman  ");

        Assert.Equal("Swordsman", asset.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void AssetDefinitionCreate_BlankName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => CreateAsset(name));
    }

    private static AssetDefinition CreateAsset(string name)
    {
        var profile = DomainFixtures.PublishedProfile();

        return AssetDefinition.Create(
            profile.ProjectId,
            profile.Id,
            new Slug("swordsman"),
            name,
            AssetCategory.Character,
            DomainFixtures.Subject("Ochre", "Rust"));
    }
}

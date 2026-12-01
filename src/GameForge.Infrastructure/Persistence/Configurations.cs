using GameForge.Core.Assets;
using GameForge.Core.Common;
using GameForge.Core.Projects;
using GameForge.Core.Recipes;
using GameForge.Core.References;
using GameForge.Core.Styles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameForge.Infrastructure.Persistence;

internal static class ColumnLimits
{
    public const int Slug = 64;
    public const int Name = 200;
    public const int Sha256 = 64;
    public const int RelativePath = 400;
    public const int EnumName = 40;
}

internal static class ValueObjectMapping
{
    public static PropertyBuilder<Slug> AsSlug(this PropertyBuilder<Slug> property) =>
        property
            .HasConversion(slug => slug.Value, value => new Slug(value))
            .HasMaxLength(ColumnLimits.Slug);

    public static PropertyBuilder<Sha256Hash> AsSha256(this PropertyBuilder<Sha256Hash> property) =>
        property
            .HasConversion(hash => hash.Value, value => new Sha256Hash(value))
            .HasMaxLength(ColumnLimits.Sha256)
            .IsFixedLength();

    public static PropertyBuilder<TEnum> AsName<TEnum>(this PropertyBuilder<TEnum> property)
        where TEnum : struct, Enum =>
        property
            .HasConversion<string>()
            .HasMaxLength(ColumnLimits.EnumName);
}

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("projects");
        builder.HasKey(project => project.Id);
        builder.Property(project => project.Id).HasConversion(id => id.Value, value => new ProjectId(value));
        builder.Property(project => project.Name).HasMaxLength(ColumnLimits.Name);
        builder.Property(project => project.Slug).AsSlug();
        builder.HasIndex(project => project.Slug).IsUnique();
    }
}

internal sealed class StyleProfileConfiguration : IEntityTypeConfiguration<StyleProfile>
{
    public void Configure(EntityTypeBuilder<StyleProfile> builder)
    {
        builder.ToTable("style_profiles");
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id).HasConversion(id => id.Value, value => new StyleProfileId(value));
        builder.Property(profile => profile.ProjectId).HasConversion(id => id.Value, value => new ProjectId(value));
        builder.Property(profile => profile.Key).AsSlug();
        builder.Property(profile => profile.Name).HasMaxLength(ColumnLimits.Name);
        builder.HasIndex(profile => new { profile.ProjectId, profile.Key }).IsUnique();

        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(profile => profile.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(profile => profile.Versions)
            .WithOne()
            .HasForeignKey(version => version.StyleProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(profile => profile.Versions)
            .HasField("_versions")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class StyleProfileVersionConfiguration : IEntityTypeConfiguration<StyleProfileVersion>
{
    public void Configure(EntityTypeBuilder<StyleProfileVersion> builder)
    {
        builder.ToTable("style_profile_versions");
        builder.HasKey(version => version.Id);
        builder.Property(version => version.Id)
            .HasConversion(id => id.Value, value => new StyleProfileVersionId(value))
            .ValueGeneratedNever();
        builder.Property(version => version.StyleProfileId)
            .HasConversion(id => id.Value, value => new StyleProfileId(value));
        builder.Property(version => version.SourceSha256).AsSha256();
        builder.Property(version => version.Sections).StoredAsJson();
        builder.Property(version => version.Palette).StoredAsJson();
        builder.HasIndex(version => new { version.StyleProfileId, version.Number }).IsUnique();
    }
}

internal sealed class ReferenceImageConfiguration : IEntityTypeConfiguration<ReferenceImage>
{
    public void Configure(EntityTypeBuilder<ReferenceImage> builder)
    {
        builder.ToTable("reference_images");
        builder.HasKey(image => image.Id);
        builder.Property(image => image.Id).HasConversion(id => id.Value, value => new ReferenceImageId(value));
        builder.Property(image => image.StyleProfileId)
            .HasConversion(id => id.Value, value => new StyleProfileId(value));
        builder.Property(image => image.RelativePath).HasMaxLength(ColumnLimits.RelativePath);
        builder.Property(image => image.Sha256).AsSha256();
        builder.Property(image => image.Kind).AsName();
        builder.Ignore(image => image.IsThirdParty);
        builder.HasIndex(image => new { image.StyleProfileId, image.RelativePath }).IsUnique();

        builder.HasOne<StyleProfile>()
            .WithMany()
            .HasForeignKey(image => image.StyleProfileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AssetDefinitionConfiguration : IEntityTypeConfiguration<AssetDefinition>
{
    public void Configure(EntityTypeBuilder<AssetDefinition> builder)
    {
        builder.ToTable("asset_definitions");
        builder.HasKey(asset => asset.Id);
        builder.Property(asset => asset.Id).HasConversion(id => id.Value, value => new AssetDefinitionId(value));
        builder.Property(asset => asset.ProjectId).HasConversion(id => id.Value, value => new ProjectId(value));
        builder.Property(asset => asset.StyleProfileId)
            .HasConversion(id => id.Value, value => new StyleProfileId(value));
        builder.Property(asset => asset.Key).AsSlug();
        builder.Property(asset => asset.Name).HasMaxLength(ColumnLimits.Name);
        builder.Property(asset => asset.Category).AsName();
        builder.Property(asset => asset.Subject).StoredAsJson();
        builder.HasIndex(asset => new { asset.ProjectId, asset.Key }).IsUnique();

        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(asset => asset.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<StyleProfile>()
            .WithMany()
            .HasForeignKey(asset => asset.StyleProfileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class GenerationRecipeConfiguration : IEntityTypeConfiguration<GenerationRecipe>
{
    public void Configure(EntityTypeBuilder<GenerationRecipe> builder)
    {
        builder.ToTable("generation_recipes");
        builder.HasKey(recipe => recipe.Id);
        builder.Property(recipe => recipe.Id).HasConversion(id => id.Value, value => new GenerationRecipeId(value));
        builder.Property(recipe => recipe.Key).AsSlug();
        builder.Property(recipe => recipe.AssetCategory).AsName();
        builder.Property(recipe => recipe.StyleProfileKey).AsSlug();
        builder.Property(recipe => recipe.SubjectDefaults).StoredAsJson();
        builder.Property(recipe => recipe.ProductionConstraints).StoredAsJson();
        builder.HasIndex(recipe => new { recipe.Key, recipe.Version }).IsUnique();
    }
}

using GameForge.Core.Assets;
using GameForge.Core.Projects;
using GameForge.Core.Recipes;
using GameForge.Core.References;
using GameForge.Core.Styles;
using Microsoft.EntityFrameworkCore;

namespace GameForge.Infrastructure.Persistence;

public sealed class GameForgeDbContext(DbContextOptions<GameForgeDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

    public DbSet<StyleProfile> StyleProfiles => Set<StyleProfile>();

    public DbSet<StyleProfileVersion> StyleProfileVersions => Set<StyleProfileVersion>();

    public DbSet<ReferenceImage> ReferenceImages => Set<ReferenceImage>();

    public DbSet<AssetDefinition> AssetDefinitions => Set<AssetDefinition>();

    public DbSet<GenerationRecipe> GenerationRecipes => Set<GenerationRecipe>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<ProjectId>().HaveConversion<TypedIdConverter<ProjectId>>();
        configurationBuilder.Properties<StyleProfileId>().HaveConversion<TypedIdConverter<StyleProfileId>>();
        configurationBuilder.Properties<StyleProfileVersionId>().HaveConversion<TypedIdConverter<StyleProfileVersionId>>();
        configurationBuilder.Properties<ReferenceImageId>().HaveConversion<TypedIdConverter<ReferenceImageId>>();
        configurationBuilder.Properties<AssetDefinitionId>().HaveConversion<TypedIdConverter<AssetDefinitionId>>();
        configurationBuilder.Properties<GenerationRecipeId>().HaveConversion<TypedIdConverter<GenerationRecipeId>>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GameForgeDbContext).Assembly);
    }
}

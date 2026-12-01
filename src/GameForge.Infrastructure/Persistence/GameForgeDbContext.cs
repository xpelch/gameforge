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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GameForgeDbContext).Assembly);
    }
}

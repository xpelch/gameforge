using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GameForge.Infrastructure.Persistence;

internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<GameForgeDbContext>
{
    public const string ConnectionStringVariable = "GAMEFORGE_CONNECTION_STRING";

    private const string MigrationsOnlyConnection = "Host=localhost;Database=gameforge_design";

    public GameForgeDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable) ?? MigrationsOnlyConnection;

        var options = new DbContextOptionsBuilder<GameForgeDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new GameForgeDbContext(options);
    }
}

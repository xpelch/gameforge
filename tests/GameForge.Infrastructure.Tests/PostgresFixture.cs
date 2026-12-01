using GameForge.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace GameForge.Infrastructure.Tests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private const string Image = "postgres:17-alpine";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image).Build();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public async Task<string> CreateMigratedDatabaseAsync()
    {
        var builder = new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = $"gameforge_{Guid.NewGuid():N}",
        };

        await using var context = CreateContext(builder.ConnectionString);
        await context.Database.MigrateAsync();
        return builder.ConnectionString;
    }

    public static GameForgeDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<GameForgeDbContext>().UseNpgsql(connectionString).Options);
}

[CollectionDefinition(Name)]
public sealed class PostgresGroup : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

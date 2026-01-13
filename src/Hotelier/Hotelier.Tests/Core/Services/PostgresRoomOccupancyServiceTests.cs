using Dapper;
using Hotelier.Core.Services;
using Hotelier.Core.Services.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Hotelier.Tests.Core.Services;

/// <summary>
/// Tests for PostgresRoomOccupancyService using Testcontainers.
/// These tests automatically spin up a PostgreSQL container for testing.
/// Requires Docker to be running on the host machine.
/// </summary>
public sealed class PostgresRoomOccupancyServiceTests : IRoomOccupancyServiceTests, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgresContainer;
    private string? _connectionString;

    public PostgresRoomOccupancyServiceTests()
    {
        _postgresContainer = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("hotelier_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .WithCleanUp(true)
            .Build();
    }

    public async ValueTask InitializeAsync()
    {
        await _postgresContainer.StartAsync();
        _connectionString = _postgresContainer.GetConnectionString();
        
        await InitializeDatabaseAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _postgresContainer.DisposeAsync();
    }

    protected override IRoomOccupancyService CreateService()
    {
        if (_connectionString == null)
        {
            throw new InvalidOperationException("Database not initialized. Tests must run after InitializeAsync.");
        }

        return new PostgresRoomOccupancyService(
            _connectionString,
            NullLogger<PostgresRoomOccupancyService>.Instance,
            new()
            {
                GroupIdValidationRuleService = new GroupIdDummyValidationService(),
                RoomCodeValidationRuleService = new RoomCodeDummyValidationService()
            });
    }

    private async Task InitializeDatabaseAsync()
    {
        if (_connectionString == null) return;

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        // Read and execute schema
        var schemaRoot = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "..", "Hotelier", "Hotelier", "Hotelier.Core", "Services", "Persistence", "Schema")); 
        var schemaPath = Path.Combine(schemaRoot, "schema.sql");
        if (File.Exists(schemaPath))
        {
            var schema = await File.ReadAllTextAsync(schemaPath);
            await connection.ExecuteAsync(schema);
        }

        var seedPath = Path.Combine(schemaRoot, "seed.sql");
        if (File.Exists(seedPath))
        {
            var seed = await File.ReadAllTextAsync(seedPath);
            await connection.ExecuteAsync(seed);
        }
    }
}

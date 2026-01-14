using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .AddCommandLine(args)
    .Build();

using var loggerFactory = LoggerFactory.Create(builder => builder.AddSimpleConsole());
var logger = loggerFactory.CreateLogger("Migrator");

var connectionString = configuration.GetConnectionString("roomoccupancy");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'roomoccupancy' was not provided. Set ConnectionStrings:roomoccupancy.");
}

var schemaPath = Path.Combine(AppContext.BaseDirectory, "schema.sql");
if (!File.Exists(schemaPath))
{
    throw new FileNotFoundException($"Schema file not found at {schemaPath}.");
}

var schemaSql = await File.ReadAllTextAsync(schemaPath);

await using var connection = new NpgsqlConnection(connectionString);
await connection.OpenAsync();

await using var command = new NpgsqlCommand(schemaSql, connection);
await command.ExecuteNonQueryAsync();

logger.LogInformation("Database schema applied successfully.");

using Npgsql;
using Testcontainers.PostgreSql;

namespace TravelAgencyManagementSystem.IntegrationTests.Repositories;

internal static class PostgresTestDatabase
{
    public static async Task RunAsync(Func<string, Task> test)
    {
        var server = Environment.GetEnvironmentVariable("TRAVEL_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(server))
        {
            await using var postgres = new PostgreSqlBuilder("postgres:17-bookworm").Build();
            await postgres.StartAsync();
            await test(postgres.GetConnectionString());
            return;
        }

        // На доступном сервере каждый тест получает собственную новую базу.
        var database = $"travel_test_{Guid.NewGuid():N}";
        var options = new NpgsqlConnectionStringBuilder(server) { Database = "postgres", Pooling = false };
        await using var admin = new NpgsqlConnection(options.ConnectionString);
        await admin.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE {database}", admin);
        await create.ExecuteNonQueryAsync();
        try
        {
            options.Database = database;
            await test(options.ConnectionString);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE {database}", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}

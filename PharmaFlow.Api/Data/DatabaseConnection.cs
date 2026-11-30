using Npgsql;
using System.Text.Json;

namespace PharmaFlow.Api.Data;

public static class DatabaseConnection
{
    public static NpgsqlDataSource CreateDataSource()
        => NpgsqlDataSource.Create(GetConnectionString());

    public static string GetConnectionString()
    {
        var connectionString = Environment.GetEnvironmentVariable("PHARMAFLOW_CONNECTION_STRING");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (File.Exists(settingsPath))
            {
                using var document = JsonDocument.Parse(File.ReadAllText(settingsPath));
                if (document.RootElement.TryGetProperty("ConnectionStrings", out var connectionStrings) &&
                    connectionStrings.TryGetProperty("Postgres", out var configuredConnection))
                {
                    connectionString = configuredConnection.GetString();
                }
            }
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "PostgreSQL is not configured. Set PHARMAFLOW_CONNECTION_STRING or update appsettings.json.");
        }

        return connectionString;
    }
}

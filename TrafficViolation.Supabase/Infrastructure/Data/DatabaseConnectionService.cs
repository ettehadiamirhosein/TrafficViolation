using System.Data;
using Npgsql;
using Microsoft.Extensions.Options;
using TrafficViolation.Supabase.Configuration;

namespace TrafficViolation.Supabase.Infrastructure.Data;

public sealed class DatabaseConnectionService
{
    private readonly DatabaseOptions _options;
    private readonly ILogger<DatabaseConnectionService> _logger;

    public DatabaseConnectionService(
        IOptions<DatabaseOptions> options,
        ILogger<DatabaseConnectionService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<NpgsqlConnection> OpenConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            throw new InvalidOperationException("Database connection string is not configured.");
        }

        // Supabase's transaction pooler (port 6543) does not support Npgsql's
        // session reset and prepared statements. Enforce compatible pooling
        // options so the second app works even if the environment string omits them.
        var connectionStringBuilder = new NpgsqlConnectionStringBuilder(_options.ConnectionString)
        {
            NoResetOnClose = true,
            MaxAutoPrepare = 0
        };

        var connection = new NpgsqlConnection(connectionStringBuilder.ConnectionString);

        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task<DatabaseConnectionResult> TestConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = await OpenConnectionAsync(cancellationToken);

            using var command = connection.CreateCommand();
            command.CommandType = CommandType.Text;
            command.CommandText =
                """
                SELECT
                    current_database() AS "DatabaseName",
                    current_setting('server_version') AS "ServerName";
                """;

            string? databaseName = null;
            string? serverName = null;

            using (var reader = await command.ExecuteReaderAsync(
                CommandBehavior.SingleRow, cancellationToken))
            {
                if (await reader.ReadAsync(cancellationToken))
                {
                    databaseName = reader.IsDBNull(0) ? null : reader.GetString(0);
                    serverName = reader.IsDBNull(1) ? null : reader.GetString(1);
                }
            }

            connection.Close();
            var closedCleanly = connection.State == ConnectionState.Closed;

            if (!string.IsNullOrWhiteSpace(databaseName) &&
                !string.IsNullOrWhiteSpace(serverName) &&
                closedCleanly)
            {
                _logger.LogInformation(
                    "Supabase PostgreSQL connection test succeeded. ServerVersion={ServerName}, Database={DatabaseName}, Closed={Closed}",
                    serverName,
                    databaseName,
                    closedCleanly);

                return new DatabaseConnectionResult(
                    IsConnected: true,
                    DatabaseName: databaseName,
                    ServerName: serverName,
                    Message: "اتصال به پایگاه داده Supabase برقرار است.");
            }

            _logger.LogWarning(
                "Supabase PostgreSQL connection test returned an incomplete result. Database={DatabaseName}, ServerVersion={ServerName}, Closed={Closed}",
                databaseName,
                serverName,
                closedCleanly);

            return new DatabaseConnectionResult(
                IsConnected: false,
                DatabaseName: databaseName,
                ServerName: serverName,
                Message: "پاسخ معتبری از پایگاه داده دریافت نشد.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Supabase PostgreSQL connection test failed.");

            return new DatabaseConnectionResult(
                IsConnected: false,
                DatabaseName: null,
                ServerName: null,
                Message: "اتصال به پایگاه داده برقرار نشد.");
        }
    }
}

public sealed record DatabaseConnectionResult(
    bool IsConnected,
    string? DatabaseName,
    string? ServerName,
    string Message);

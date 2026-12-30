using System.Data;
using Npgsql;

namespace TrafficViolation.Supabase.Infrastructure.Data;

internal static class RepositorySupport
{
    public static async Task<(NpgsqlConnection Connection, bool OwnsConnection)> AcquireConnectionAsync(
        DatabaseConnectionService connectionService,
        DatabaseSession? session,
        CancellationToken cancellationToken)
    {
        if (session is not null)
        {
            return (session.Connection, false);
        }

        var connection = await connectionService.OpenConnectionAsync(cancellationToken);
        return (connection, true);
    }

    public static NpgsqlCommand CreateCommand(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string commandText)
    {
        var command = connection.CreateCommand();
        command.CommandType = CommandType.Text;
        command.CommandText = commandText;
        command.Transaction = transaction;
        return command;
    }
}

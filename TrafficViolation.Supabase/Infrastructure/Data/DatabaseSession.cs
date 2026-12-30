using Npgsql;

namespace TrafficViolation.Supabase.Infrastructure.Data;

public sealed class DatabaseSession
{
    public DatabaseSession(NpgsqlConnection connection, NpgsqlTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(connection);
        Connection = connection;
        Transaction = transaction;
    }

    public NpgsqlConnection Connection { get; }

    public NpgsqlTransaction? Transaction { get; }
}

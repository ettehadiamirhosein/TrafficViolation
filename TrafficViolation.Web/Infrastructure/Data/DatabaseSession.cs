using Microsoft.Data.SqlClient;

namespace TrafficViolation.Web.Infrastructure.Data;

public sealed class DatabaseSession
{
    public DatabaseSession(SqlConnection connection, SqlTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(connection);
        Connection = connection;
        Transaction = transaction;
    }

    public SqlConnection Connection { get; }

    public SqlTransaction? Transaction { get; }
}

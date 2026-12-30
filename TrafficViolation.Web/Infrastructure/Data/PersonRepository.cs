using System.Data;
using Microsoft.Data.SqlClient;
using TrafficViolation.Web.Models;

namespace TrafficViolation.Web.Infrastructure.Data;

public sealed class PersonRepository
{
    private readonly DatabaseConnectionService _connectionService;

    public PersonRepository(DatabaseConnectionService connectionService)
    {
        _connectionService = connectionService;
    }

    public async Task<Person?> GetByNationalIdAsync(
        string nationalId,
        DatabaseSession? session = null,
        CancellationToken cancellationToken = default)
    {
        var (connection, ownsConnection) = await RepositorySupport.AcquireConnectionAsync(
            _connectionService, session, cancellationToken);

        try
        {
            using var command = RepositorySupport.CreateCommand(
                connection,
                session?.Transaction,
                """
                SELECT NationalId, FirstName, LastName, [Image]
                FROM dbo.Person
                WHERE NationalId = @NationalId;
                """);

            command.Parameters.Add(new SqlParameter("@NationalId", SqlDbType.VarChar, 10)
            {
                Value = nationalId
            });

            await using var reader = await command.ExecuteReaderAsync(
                CommandBehavior.SingleRow, cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return new Person
            {
                NationalId = reader.GetString(0),
                FirstName = reader.GetString(1),
                LastName = reader.GetString(2),
                Image = reader.IsDBNull(3) ? null : (byte[])reader[3]
            };
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }

    public async Task<bool> ExistsAsync(
        string nationalId,
        DatabaseSession? session = null,
        CancellationToken cancellationToken = default)
    {
        var (connection, ownsConnection) = await RepositorySupport.AcquireConnectionAsync(
            _connectionService, session, cancellationToken);

        try
        {
            using var command = RepositorySupport.CreateCommand(
                connection,
                session?.Transaction,
                """
                SELECT CAST(
                    CASE
                        WHEN EXISTS (
                            SELECT 1
                            FROM dbo.Person
                            WHERE NationalId = @NationalId
                        )
                        THEN 1
                        ELSE 0
                    END AS BIT);
                """);

            command.Parameters.Add(new SqlParameter("@NationalId", SqlDbType.VarChar, 10)
            {
                Value = nationalId
            });

            var result = await command.ExecuteScalarAsync(cancellationToken);
            return result is not null && result is not DBNull && Convert.ToBoolean(result);
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }

    public async Task<IReadOnlyList<Person>> GetAllAsync(
        DatabaseSession? session = null,
        CancellationToken cancellationToken = default)
    {
        var (connection, ownsConnection) = await RepositorySupport.AcquireConnectionAsync(
            _connectionService, session, cancellationToken);

        try
        {
            using var command = RepositorySupport.CreateCommand(
                connection,
                session?.Transaction,
                """
                SELECT NationalId, FirstName, LastName
                FROM dbo.Person
                ORDER BY LastName ASC, FirstName ASC, NationalId ASC;
                """);

            var people = new List<Person>();

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                people.Add(new Person
                {
                    NationalId = reader.GetString(0),
                    FirstName = reader.GetString(1),
                    LastName = reader.GetString(2),
                    Image = null
                });
            }

            return people;
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }

    public async Task<int> AddAsync(
        Person person,
        DatabaseSession? session = null,
        CancellationToken cancellationToken = default)
    {
        var (connection, ownsConnection) = await RepositorySupport.AcquireConnectionAsync(
            _connectionService, session, cancellationToken);

        try
        {
            using var command = RepositorySupport.CreateCommand(
                connection,
                session?.Transaction,
                """
                INSERT INTO dbo.Person
                (
                    NationalId,
                    FirstName,
                    LastName,
                    [Image]
                )
                VALUES
                (
                    @NationalId,
                    @FirstName,
                    @LastName,
                    @Image
                );
                """);

            command.Parameters.Add(new SqlParameter("@NationalId", SqlDbType.VarChar, 10)
            {
                Value = person.NationalId
            });
            command.Parameters.Add(new SqlParameter("@FirstName", SqlDbType.NVarChar, 50)
            {
                Value = person.FirstName
            });
            command.Parameters.Add(new SqlParameter("@LastName", SqlDbType.NVarChar, 50)
            {
                Value = person.LastName
            });
            command.Parameters.Add(new SqlParameter("@Image", SqlDbType.VarBinary, -1)
            {
                Value = person.Image is null ? DBNull.Value : person.Image
            });

            return await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }

    public async Task<int> UpdateAsync(
        string nationalId,
        string firstName,
        string lastName,
        byte[]? replacementImage,
        bool replaceImage,
        DatabaseSession? session = null,
        CancellationToken cancellationToken = default)
    {
        var (connection, ownsConnection) = await RepositorySupport.AcquireConnectionAsync(
            _connectionService, session, cancellationToken);

        try
        {
            using var command = RepositorySupport.CreateCommand(
                connection,
                session?.Transaction,
                """
                UPDATE dbo.Person
                SET
                    FirstName = @FirstName,
                    LastName = @LastName,
                    [Image] = CASE
                        WHEN @ReplaceImage = 1 THEN @Image
                        ELSE [Image]
                    END
                WHERE NationalId = @NationalId;
                """);

            command.Parameters.Add(new SqlParameter("@NationalId", SqlDbType.VarChar, 10)
            {
                Value = nationalId
            });
            command.Parameters.Add(new SqlParameter("@FirstName", SqlDbType.NVarChar, 50)
            {
                Value = firstName
            });
            command.Parameters.Add(new SqlParameter("@LastName", SqlDbType.NVarChar, 50)
            {
                Value = lastName
            });
            command.Parameters.Add(new SqlParameter("@Image", SqlDbType.VarBinary, -1)
            {
                Value = replacementImage is null ? DBNull.Value : replacementImage
            });
            command.Parameters.Add(new SqlParameter("@ReplaceImage", SqlDbType.Bit)
            {
                Value = replaceImage
            });

            return await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }
}

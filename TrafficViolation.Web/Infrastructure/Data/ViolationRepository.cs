using System.Data;
using Microsoft.Data.SqlClient;
using TrafficViolation.Web.Models;

namespace TrafficViolation.Web.Infrastructure.Data;

public sealed class ViolationRepository
{
    private readonly DatabaseConnectionService _connectionService;

    public ViolationRepository(DatabaseConnectionService connectionService)
    {
        _connectionService = connectionService;
    }

    public async Task<Violation?> GetByKeyAsync(
        string personNationalId,
        string plateNumber,
        DateTime violationDateTime,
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
                SELECT
                    PersonNationalId,
                    PlateNumber,
                    ViolationDateTime,
                    ViolationType,
                    FineAmount
                FROM dbo.Violation
                WHERE PersonNationalId = @PersonNationalId
                  AND PlateNumber = @PlateNumber
                  AND ViolationDateTime = @ViolationDateTime;
                """);

            command.Parameters.Add(new SqlParameter("@PersonNationalId", SqlDbType.VarChar, 10)
            {
                Value = personNationalId
            });
            command.Parameters.Add(new SqlParameter("@PlateNumber", SqlDbType.NVarChar, 20)
            {
                Value = plateNumber
            });
            command.Parameters.Add(new SqlParameter("@ViolationDateTime", SqlDbType.DateTime2)
            {
                Scale = 3,
                Value = violationDateTime
            });

            await using var reader = await command.ExecuteReaderAsync(
                CommandBehavior.SingleRow, cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return new Violation
            {
                PersonNationalId = reader.GetString(0),
                PlateNumber = reader.GetString(1),
                ViolationDateTime = reader.GetDateTime(2),
                ViolationType = reader.GetString(3),
                FineAmount = reader.GetDecimal(4)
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

    public async Task<int> AddAsync(
        Violation violation,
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
                INSERT INTO dbo.Violation
                (
                    PersonNationalId,
                    PlateNumber,
                    ViolationDateTime,
                    ViolationType,
                    FineAmount
                )
                VALUES
                (
                    @PersonNationalId,
                    @PlateNumber,
                    @ViolationDateTime,
                    @ViolationType,
                    @FineAmount
                );
                """);

            AddKeyParameters(command, violation.PersonNationalId, violation.PlateNumber, violation.ViolationDateTime);
            command.Parameters.Add(new SqlParameter("@ViolationType", SqlDbType.NVarChar, 100)
            {
                Value = violation.ViolationType
            });
            command.Parameters.Add(new SqlParameter("@FineAmount", SqlDbType.Decimal)
            {
                Precision = 12,
                Scale = 2,
                Value = violation.FineAmount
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
        string personNationalId,
        string plateNumber,
        DateTime violationDateTime,
        string violationType,
        decimal fineAmount,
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
                UPDATE dbo.Violation
                SET
                    ViolationType = @ViolationType,
                    FineAmount = @FineAmount
                WHERE PersonNationalId = @PersonNationalId
                  AND PlateNumber = @PlateNumber
                  AND ViolationDateTime = @ViolationDateTime;
                """);

            AddKeyParameters(command, personNationalId, plateNumber, violationDateTime);
            command.Parameters.Add(new SqlParameter("@ViolationType", SqlDbType.NVarChar, 100)
            {
                Value = violationType
            });
            command.Parameters.Add(new SqlParameter("@FineAmount", SqlDbType.Decimal)
            {
                Precision = 12,
                Scale = 2,
                Value = fineAmount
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

    public async Task<IReadOnlyList<PersonPlateFineSummary>> GetPersonPlateSummariesAsync(
        string personNationalId,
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
                SELECT
                    v.PlateNumber,
                    SUM(v.FineAmount) AS TotalFine,
                    COUNT(*) AS ViolationCount
                FROM dbo.Violation AS v
                INNER JOIN dbo.Person AS p
                    ON p.NationalId = v.PersonNationalId
                WHERE v.PersonNationalId = @NationalId
                GROUP BY v.PlateNumber
                ORDER BY v.PlateNumber ASC;
                """);

            command.Parameters.Add(new SqlParameter("@NationalId", SqlDbType.VarChar, 10)
            {
                Value = personNationalId
            });

            var summaries = new List<PersonPlateFineSummary>();

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                summaries.Add(new PersonPlateFineSummary
                {
                    PlateNumber = reader.GetString(0),
                    TotalFine = reader.GetDecimal(1),
                    ViolationCount = reader.GetInt32(2)
                });
            }

            return summaries;
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }

    public async Task<IReadOnlyList<ViolationDetail>> GetByPersonAndDateRangeAsync(
        string personNationalId,
        DateOnly fromDate,
        DateOnly toDate,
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
                SELECT
                    v.ViolationDateTime,
                    v.PlateNumber,
                    v.ViolationType,
                    v.FineAmount
                FROM dbo.Violation AS v
                INNER JOIN dbo.Person AS p
                    ON p.NationalId = v.PersonNationalId
                INNER JOIN dbo.Car AS c
                    ON c.PlateNumber = v.PlateNumber
                WHERE v.PersonNationalId = @NationalId
                  AND v.ViolationDateTime >= @FromDate
                  AND v.ViolationDateTime < DATEADD(DAY, 1, @ToDate)
                ORDER BY v.ViolationDateTime DESC, v.PlateNumber ASC;
                """);

            command.Parameters.Add(new SqlParameter("@NationalId", SqlDbType.VarChar, 10)
            {
                Value = personNationalId
            });
            command.Parameters.Add(new SqlParameter("@FromDate", SqlDbType.Date)
            {
                Value = fromDate.ToDateTime(TimeOnly.MinValue)
            });
            command.Parameters.Add(new SqlParameter("@ToDate", SqlDbType.Date)
            {
                Value = toDate.ToDateTime(TimeOnly.MinValue)
            });

            var details = new List<ViolationDetail>();

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                details.Add(new ViolationDetail
                {
                    ViolationDateTime = reader.GetDateTime(0),
                    PlateNumber = reader.GetString(1),
                    ViolationType = reader.GetString(2),
                    FineAmount = reader.GetDecimal(3)
                });
            }

            return details;
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }

    public async Task<IReadOnlyList<PersonFineSummary>> GetPersonSummariesByPlateAsync(
        string plateNumber,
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
                SELECT
                    p.NationalId,
                    p.FirstName,
                    p.LastName,
                    SUM(v.FineAmount) AS TotalFine,
                    COUNT(*) AS ViolationCount
                FROM dbo.Violation AS v
                INNER JOIN dbo.Person AS p
                    ON p.NationalId = v.PersonNationalId
                WHERE v.PlateNumber = @PlateNumber
                GROUP BY p.NationalId, p.FirstName, p.LastName
                ORDER BY TotalFine DESC, p.LastName ASC, p.FirstName ASC;
                """);

            command.Parameters.Add(new SqlParameter("@PlateNumber", SqlDbType.NVarChar, 20)
            {
                Value = plateNumber
            });

            var summaries = new List<PersonFineSummary>();

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                summaries.Add(new PersonFineSummary
                {
                    NationalId = reader.GetString(0),
                    FirstName = reader.GetString(1),
                    LastName = reader.GetString(2),
                    TotalFine = reader.GetDecimal(3),
                    ViolationCount = reader.GetInt32(4)
                });
            }

            return summaries;
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }

    private static void AddKeyParameters(
        SqlCommand command,
        string personNationalId,
        string plateNumber,
        DateTime violationDateTime)
    {
        command.Parameters.Add(new SqlParameter("@PersonNationalId", SqlDbType.VarChar, 10)
        {
            Value = personNationalId
        });
        command.Parameters.Add(new SqlParameter("@PlateNumber", SqlDbType.NVarChar, 20)
        {
            Value = plateNumber
        });
        command.Parameters.Add(new SqlParameter("@ViolationDateTime", SqlDbType.DateTime2)
        {
            Scale = 3,
            Value = violationDateTime
        });
    }
}

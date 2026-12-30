using System.Data;
using Npgsql;
using NpgsqlTypes;
using TrafficViolation.Supabase.Models;

namespace TrafficViolation.Supabase.Infrastructure.Data;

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
                    "PersonNationalId",
                    "PlateNumber",
                    "ViolationDateTime",
                    "ViolationType",
                    "FineAmount"
                FROM traffic."Violation"
                WHERE "PersonNationalId" = @PersonNationalId
                  AND "PlateNumber" = @PlateNumber
                  AND "ViolationDateTime" = @ViolationDateTime;
                """);

            command.Parameters.Add(new NpgsqlParameter("@PersonNationalId", NpgsqlDbType.Varchar)
            {
                Value = personNationalId
            });
            command.Parameters.Add(new NpgsqlParameter("@PlateNumber", NpgsqlDbType.Varchar)
            {
                Value = plateNumber
            });
            command.Parameters.Add(new NpgsqlParameter("@ViolationDateTime", NpgsqlDbType.Timestamp)
            {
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
                INSERT INTO traffic."Violation"
                (
                    "PersonNationalId",
                    "PlateNumber",
                    "ViolationDateTime",
                    "ViolationType",
                    "FineAmount"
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
            command.Parameters.Add(new NpgsqlParameter("@ViolationType", NpgsqlDbType.Varchar)
            {
                Value = violation.ViolationType
            });
            command.Parameters.Add(new NpgsqlParameter("@FineAmount", NpgsqlDbType.Numeric)
            {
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
                UPDATE traffic."Violation"
                SET
                    "ViolationType" = @ViolationType,
                    "FineAmount" = @FineAmount
                WHERE "PersonNationalId" = @PersonNationalId
                  AND "PlateNumber" = @PlateNumber
                  AND "ViolationDateTime" = @ViolationDateTime;
                """);

            AddKeyParameters(command, personNationalId, plateNumber, violationDateTime);
            command.Parameters.Add(new NpgsqlParameter("@ViolationType", NpgsqlDbType.Varchar)
            {
                Value = violationType
            });
            command.Parameters.Add(new NpgsqlParameter("@FineAmount", NpgsqlDbType.Numeric)
            {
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
                    v."PlateNumber",
                    SUM(v."FineAmount") AS "TotalFine",
                    COUNT(*)::integer AS "ViolationCount"
                FROM traffic."Violation" AS v
                INNER JOIN traffic."Person" AS p
                    ON p."NationalId" = v."PersonNationalId"
                WHERE v."PersonNationalId" = @NationalId
                GROUP BY v."PlateNumber"
                ORDER BY v."PlateNumber" ASC;
                """);

            command.Parameters.Add(new NpgsqlParameter("@NationalId", NpgsqlDbType.Varchar)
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
                    v."ViolationDateTime",
                    v."PlateNumber",
                    v."ViolationType",
                    v."FineAmount"
                FROM traffic."Violation" AS v
                INNER JOIN traffic."Person" AS p
                    ON p."NationalId" = v."PersonNationalId"
                INNER JOIN traffic."Car" AS c
                    ON c."PlateNumber" = v."PlateNumber"
                WHERE v."PersonNationalId" = @NationalId
                  AND v."ViolationDateTime" >= @FromDate
                  AND v."ViolationDateTime" < (@ToDate + 1)
                ORDER BY v."ViolationDateTime" DESC, v."PlateNumber" ASC;
                """);

            command.Parameters.Add(new NpgsqlParameter("@NationalId", NpgsqlDbType.Varchar)
            {
                Value = personNationalId
            });
            command.Parameters.Add(new NpgsqlParameter("@FromDate", NpgsqlDbType.Date)
            {
                Value = fromDate
            });
            command.Parameters.Add(new NpgsqlParameter("@ToDate", NpgsqlDbType.Date)
            {
                Value = toDate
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
                    p."NationalId",
                    p."FirstName",
                    p."LastName",
                    SUM(v."FineAmount") AS "TotalFine",
                    COUNT(*)::integer AS "ViolationCount"
                FROM traffic."Violation" AS v
                INNER JOIN traffic."Person" AS p
                    ON p."NationalId" = v."PersonNationalId"
                WHERE v."PlateNumber" = @PlateNumber
                GROUP BY p."NationalId", p."FirstName", p."LastName"
                ORDER BY "TotalFine" DESC, p."LastName" ASC, p."FirstName" ASC;
                """);

            command.Parameters.Add(new NpgsqlParameter("@PlateNumber", NpgsqlDbType.Varchar)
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
        NpgsqlCommand command,
        string personNationalId,
        string plateNumber,
        DateTime violationDateTime)
    {
        command.Parameters.Add(new NpgsqlParameter("@PersonNationalId", NpgsqlDbType.Varchar)
        {
            Value = personNationalId
        });
        command.Parameters.Add(new NpgsqlParameter("@PlateNumber", NpgsqlDbType.Varchar)
        {
            Value = plateNumber
        });
        command.Parameters.Add(new NpgsqlParameter("@ViolationDateTime", NpgsqlDbType.Timestamp)
        {
            Value = violationDateTime
        });
    }
}

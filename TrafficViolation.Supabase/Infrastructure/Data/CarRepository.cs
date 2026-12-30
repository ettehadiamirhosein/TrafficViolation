using System.Data;
using Npgsql;
using NpgsqlTypes;
using TrafficViolation.Supabase.Models;

namespace TrafficViolation.Supabase.Infrastructure.Data;

public sealed class CarRepository
{
    private readonly DatabaseConnectionService _connectionService;

    public CarRepository(DatabaseConnectionService connectionService)
    {
        _connectionService = connectionService;
    }

    public async Task<Car?> GetByPlateNumberAsync(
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
                SELECT "PlateNumber", "VehicleType", "ManufactureYear"
                FROM traffic."Car"
                WHERE "PlateNumber" = @PlateNumber;
                """);

            command.Parameters.Add(new NpgsqlParameter("@PlateNumber", NpgsqlDbType.Varchar)
            {
                Value = plateNumber
            });

            await using var reader = await command.ExecuteReaderAsync(
                CommandBehavior.SingleRow, cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return new Car
            {
                PlateNumber = reader.GetString(0),
                VehicleType = reader.GetString(1),
                ManufactureYear = reader.GetInt16(2)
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
                SELECT EXISTS (
                    SELECT 1
                    FROM traffic."Car"
                    WHERE "PlateNumber" = @PlateNumber
                );
                """);

            command.Parameters.Add(new NpgsqlParameter("@PlateNumber", NpgsqlDbType.Varchar)
            {
                Value = plateNumber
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

    public async Task<IReadOnlyList<Car>> GetAllAsync(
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
                SELECT "PlateNumber", "VehicleType", "ManufactureYear"
                FROM traffic."Car"
                ORDER BY "PlateNumber" ASC;
                """);

            var cars = new List<Car>();

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                cars.Add(new Car
                {
                    PlateNumber = reader.GetString(0),
                    VehicleType = reader.GetString(1),
                    ManufactureYear = reader.GetInt16(2)
                });
            }

            return cars;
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
        Car car,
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
                INSERT INTO traffic."Car"
                (
                    "PlateNumber",
                    "VehicleType",
                    "ManufactureYear"
                )
                VALUES
                (
                    @PlateNumber,
                    @VehicleType,
                    @ManufactureYear
                );
                """);

            command.Parameters.Add(new NpgsqlParameter("@PlateNumber", NpgsqlDbType.Varchar)
            {
                Value = car.PlateNumber
            });
            command.Parameters.Add(new NpgsqlParameter("@VehicleType", NpgsqlDbType.Varchar)
            {
                Value = car.VehicleType
            });
            command.Parameters.Add(new NpgsqlParameter("@ManufactureYear", NpgsqlDbType.Smallint)
            {
                Value = car.ManufactureYear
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
        string plateNumber,
        string vehicleType,
        short manufactureYear,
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
                UPDATE traffic."Car"
                SET
                    "VehicleType" = @VehicleType,
                    "ManufactureYear" = @ManufactureYear
                WHERE "PlateNumber" = @PlateNumber;
                """);

            command.Parameters.Add(new NpgsqlParameter("@PlateNumber", NpgsqlDbType.Varchar)
            {
                Value = plateNumber
            });
            command.Parameters.Add(new NpgsqlParameter("@VehicleType", NpgsqlDbType.Varchar)
            {
                Value = vehicleType
            });
            command.Parameters.Add(new NpgsqlParameter("@ManufactureYear", NpgsqlDbType.Smallint)
            {
                Value = manufactureYear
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

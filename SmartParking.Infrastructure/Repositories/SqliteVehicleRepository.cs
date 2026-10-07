using Microsoft.Data.Sqlite;
using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

namespace SmartParking.Infrastructure.Repositories
{
    public class SqliteVehicleRepository : IVehicleRepository
    {
        private readonly string _connectionString;

        public SqliteVehicleRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void Add(Vehicle vehicle)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                INSERT INTO Vehicles
                (
                    ID,
                    LicensePlate,
                    VehicleType
                )
                VALUES
                (
                    @ID,
                    @LicensePlate,
                    @VehicleType
                );
            ";

            command.Parameters.AddWithValue(
                "@ID",
                vehicle.ID
            );

            command.Parameters.AddWithValue(
                "@LicensePlate",
                vehicle.LicensePlate
            );

            command.Parameters.AddWithValue(
                "@VehicleType",
                (int)vehicle.VehicleType
            );

            command.ExecuteNonQuery();
        }

        public List<Vehicle> GetAll()
        {
            var vehicles = new List<Vehicle>();

            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    ID,
                    LicensePlate,
                    VehicleType
                FROM Vehicles;
            ";

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var vehicle = new Vehicle
                {
                    ID = reader.GetInt32(0),

                    LicensePlate =
                        reader.GetString(1),

                    VehicleType =
                        (VehicleType)reader.GetInt32(2)
                };

                vehicles.Add(vehicle);
            }

            return vehicles;
        }

        public Vehicle? GetById(int id)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    ID,
                    LicensePlate,
                    VehicleType
                FROM Vehicles
                WHERE ID = @ID;
            ";

            command.Parameters.AddWithValue(
                "@ID",
                id
            );

            using var reader = command.ExecuteReader();

            if (reader.Read())
            {
                return new Vehicle
                {
                    ID = reader.GetInt32(0),

                    LicensePlate =
                        reader.GetString(1),

                    VehicleType =
                        (VehicleType)reader.GetInt32(2)
                };
            }

            return null;
        }

        public Vehicle? GetByLicensePlate(
            string licensePlate)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    ID,
                    LicensePlate,
                    VehicleType
                FROM Vehicles
                WHERE LicensePlate = @LicensePlate;
            ";

            command.Parameters.AddWithValue(
                "@LicensePlate",
                licensePlate
            );

            using var reader = command.ExecuteReader();

            if (reader.Read())
            {
                return new Vehicle
                {
                    ID = reader.GetInt32(0),

                    LicensePlate =
                        reader.GetString(1),

                    VehicleType =
                        (VehicleType)reader.GetInt32(2)
                };
            }

            return null;
        }
    }
}
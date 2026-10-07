using Microsoft.Data.Sqlite;

namespace SmartParking.Infrastructure.Data
{
    public class DatabaseInitializer
    {
        private readonly string _connectionString;

        public DatabaseInitializer(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void Initialize()
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            // Bật kiểm tra khóa ngoại
            using var pragmaCommand = connection.CreateCommand();

            pragmaCommand.CommandText =
                "PRAGMA foreign_keys = ON;";

            pragmaCommand.ExecuteNonQuery();


            // =========================
            // TABLE VEHICLES
            // =========================

            using var vehicleCommand =
                connection.CreateCommand();

            vehicleCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS Vehicles
                (
                    ID INTEGER PRIMARY KEY,
                    LicensePlate TEXT NOT NULL UNIQUE,
                    VehicleType INTEGER NOT NULL
                );
            ";

            vehicleCommand.ExecuteNonQuery();


            // =========================
            // TABLE PARKING SLOTS
            // =========================

            using var slotCommand =
                connection.CreateCommand();

            slotCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS ParkingSlots
                (
                    ID INTEGER PRIMARY KEY,
                    SlotNumber TEXT NOT NULL UNIQUE,
                    Status INTEGER NOT NULL
                );
            ";

            slotCommand.ExecuteNonQuery();


            // =========================
            // TABLE PARKING SESSIONS
            // =========================

            using var sessionCommand =
                connection.CreateCommand();

            sessionCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS ParkingSessions
                (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,

                    VehicleID INTEGER NOT NULL,

                    ParkingSlotID INTEGER NOT NULL,

                    EntryTime TEXT NOT NULL,

                    ExitTime TEXT NULL,

                    Fee REAL NOT NULL DEFAULT 0,

                    Status INTEGER NOT NULL,

                    FOREIGN KEY (VehicleID)
                        REFERENCES Vehicles(ID),

                    FOREIGN KEY (ParkingSlotID)
                        REFERENCES ParkingSlots(ID)
                );
            ";

            sessionCommand.ExecuteNonQuery();
        }
    }
}
using Microsoft.Data.Sqlite;
using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

namespace SmartParking.Infrastructure.Repositories
{
    public class SqliteParkingSessionRepository : IParkingSessionRepository
    {
        private readonly string _connectionString;

        public SqliteParkingSessionRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void Add(ParkingSession session)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                INSERT INTO ParkingSessions
                (
                    VehicleID,
                    ParkingSlotID,
                    EntryTime,
                    ExitTime,
                    Fee,
                    Status
                )
                VALUES
                (
                    @VehicleID,
                    @ParkingSlotID,
                    @EntryTime,
                    @ExitTime,
                    @Fee,
                    @Status
                );

                SELECT last_insert_rowid();
            ";

            command.Parameters.AddWithValue(
                "@VehicleID",
                session.VehicleID
            );

            command.Parameters.AddWithValue(
                "@ParkingSlotID",
                session.ParkingSlot
            );

            command.Parameters.AddWithValue(
                "@EntryTime",
                session.EntryTime.ToString("O")
            );

            command.Parameters.AddWithValue(
                "@ExitTime",
                session.ExitTime.HasValue
                    ? session.ExitTime.Value.ToString("O")
                    : DBNull.Value
            );

            command.Parameters.AddWithValue(
                "@Fee",
                session.Fee
            );

            command.Parameters.AddWithValue(
                "@Status",
                (int)session.Status
            );

            long id = (long)command.ExecuteScalar()!;

            session.ID = (int)id;
        }

        public void Update(ParkingSession session)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                UPDATE ParkingSessions
                SET
                    VehicleID = @VehicleID,
                    ParkingSlotID = @ParkingSlotID,
                    EntryTime = @EntryTime,
                    ExitTime = @ExitTime,
                    Fee = @Fee,
                    Status = @Status
                WHERE ID = @ID;
            ";

            command.Parameters.AddWithValue(
                "@ID",
                session.ID
            );

            command.Parameters.AddWithValue(
                "@VehicleID",
                session.VehicleID
            );

            command.Parameters.AddWithValue(
                "@ParkingSlotID",
                session.ParkingSlot
            );

            command.Parameters.AddWithValue(
                "@EntryTime",
                session.EntryTime.ToString("O")
            );

            command.Parameters.AddWithValue(
                "@ExitTime",
                session.ExitTime.HasValue
                    ? session.ExitTime.Value.ToString("O")
                    : DBNull.Value
            );

            command.Parameters.AddWithValue(
                "@Fee",
                session.Fee
            );

            command.Parameters.AddWithValue(
                "@Status",
                (int)session.Status
            );

            int affectedRows = command.ExecuteNonQuery();

            if (affectedRows == 0)
            {
                throw new Exception(
                    "Không tìm thấy ParkingSession cần cập nhật"
                );
            }
        }

        public List<ParkingSession> GetAll()
        {
            var sessions = new List<ParkingSession>();

            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    ID,
                    VehicleID,
                    ParkingSlotID,
                    EntryTime,
                    ExitTime,
                    Fee,
                    Status
                FROM ParkingSessions
                ORDER BY ID;
            ";

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                sessions.Add(ReadSession(reader));
            }

            return sessions;
        }

        public ParkingSession? GetActiveSessionByVehicleId(int vehicleId)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    ID,
                    VehicleID,
                    ParkingSlotID,
                    EntryTime,
                    ExitTime,
                    Fee,
                    Status
                FROM ParkingSessions
                WHERE VehicleID = @VehicleID
                  AND Status = @Status
                ORDER BY ID DESC
                LIMIT 1;
            ";

            command.Parameters.AddWithValue(
                "@VehicleID",
                vehicleId
            );

            command.Parameters.AddWithValue(
                "@Status",
                (int)ParkingSessionStatus.Active
            );

            using var reader = command.ExecuteReader();

            if (reader.Read())
            {
                return ReadSession(reader);
            }

            return null;
        }

        private ParkingSession ReadSession(SqliteDataReader reader)
        {
            DateTime? exitTime = null;

            if (!reader.IsDBNull(4))
            {
                exitTime = DateTime.Parse(
                    reader.GetString(4)
                );
            }

            return new ParkingSession
            {
                ID = reader.GetInt32(0),

                VehicleID = reader.GetInt32(1),

                ParkingSlot = reader.GetInt32(2),

                EntryTime = DateTime.Parse(
                    reader.GetString(3)
                ),

                ExitTime = exitTime,

                Fee = reader.GetDecimal(5),

                Status =
                    (ParkingSessionStatus)reader.GetInt32(6)
            };
        }
    }
}
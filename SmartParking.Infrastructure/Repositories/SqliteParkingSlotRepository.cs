using Microsoft.Data.Sqlite;
using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

namespace SmartParking.Infrastructure.Repositories
{
    public class SqliteParkingSlotRepository : IParkingSlotRepository
    {
        private readonly string _connectionString;

        public SqliteParkingSlotRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void Add(ParkingSlot slot)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                INSERT INTO ParkingSlots
                (
                    ID,
                    SlotNumber,
                    Status
                )
                VALUES
                (
                    @ID,
                    @SlotNumber,
                    @Status
                );
            ";

            command.Parameters.AddWithValue(
                "@ID",
                slot.ID
            );

            command.Parameters.AddWithValue(
                "@SlotNumber",
                slot.SlotNumber
            );

            command.Parameters.AddWithValue(
                "@Status",
                (int)slot.Status
            );

            command.ExecuteNonQuery();
        }
        public void Update(ParkingSlot slot)
{
    using var connection =
        new SqliteConnection(_connectionString);

    connection.Open();

    using var command = connection.CreateCommand();

    command.CommandText = @"
        UPDATE ParkingSlots
        SET
            SlotNumber = @SlotNumber,
            Status = @Status
        WHERE ID = @ID;
    ";

    command.Parameters.AddWithValue(
        "@ID",
        slot.ID
    );

    command.Parameters.AddWithValue(
        "@SlotNumber",
        slot.SlotNumber
    );

    command.Parameters.AddWithValue(
        "@Status",
        (int)slot.Status
    );

    int affectedRows = command.ExecuteNonQuery();

    if (affectedRows == 0)
    {
        throw new Exception(
            "Không tìm thấy ParkingSlot cần cập nhật"
        );
    }
}

        public List<ParkingSlot> GetAll()
        {
            var slots = new List<ParkingSlot>();

            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    ID,
                    SlotNumber,
                    Status
                FROM ParkingSlots;
            ";

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var slot = new ParkingSlot
                {
                    ID = reader.GetInt32(0),

                    SlotNumber =
                        reader.GetString(1),

                    Status =
                        (ParkingSlotStatus)reader.GetInt32(2)
                };

                slots.Add(slot);
            }

            return slots;
        }

        public ParkingSlot? GetById(int id)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    ID,
                    SlotNumber,
                    Status
                FROM ParkingSlots
                WHERE ID = @ID;
            ";

            command.Parameters.AddWithValue(
                "@ID",
                id
            );

            using var reader = command.ExecuteReader();

            if (reader.Read())
            {
                return new ParkingSlot
                {
                    ID = reader.GetInt32(0),

                    SlotNumber =
                        reader.GetString(1),

                    Status =
                        (ParkingSlotStatus)reader.GetInt32(2)
                };
            }

            return null;
        }

        public ParkingSlot? GetBySlotNumber(string slotNumber)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    ID,
                    SlotNumber,
                    Status
                FROM ParkingSlots
                WHERE SlotNumber = @SlotNumber;
            ";

            command.Parameters.AddWithValue(
                "@SlotNumber",
                slotNumber
            );

            using var reader = command.ExecuteReader();

            if (reader.Read())
            {
                return new ParkingSlot
                {
                    ID = reader.GetInt32(0),

                    SlotNumber =
                        reader.GetString(1),

                    Status =
                        (ParkingSlotStatus)reader.GetInt32(2)
                };
            }

            return null;
        }

        public ParkingSlot? GetAvailableSlot()
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    ID,
                    SlotNumber,
                    Status
                FROM ParkingSlots
                WHERE Status = @Status
                LIMIT 1;
            ";

            command.Parameters.AddWithValue(
                "@Status",
                (int)ParkingSlotStatus.Available
            );

            using var reader = command.ExecuteReader();

            if (reader.Read())
            {
                return new ParkingSlot
                {
                    ID = reader.GetInt32(0),

                    SlotNumber =
                        reader.GetString(1),

                    Status =
                        (ParkingSlotStatus)reader.GetInt32(2)
                };
            }

            return null;
        }
    }
}
using SmartParking.Domain.Enums;

namespace SmartParking.Domain.DomainModels
{
    public class ParkingSession
    {
        public int ID { get; set; }

        public int VehicleID { get; set; }

        public int ParkingSlot { get; set; }

        public DateTime EntryTime { get; set; }

        public DateTime? ExitTime { get; set; }

        public decimal Fee { get; set; }

        public ParkingSessionStatus Status { get; set; }
    }
}
using SmartParking.Domain.Enums;

namespace SmartParking.Domain.DomainModels
{
    public class ParkingSlot
    {
        public int ID { get; set; }

        public string SlotNumber { get; set; } = "";

        public ParkingSlotStatus Status { get; set; }
        public int ParkingAreaID { get; set; }

        public VehicleType VehicleType { get; set; }
    }
}
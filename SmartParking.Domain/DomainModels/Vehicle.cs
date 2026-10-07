using SmartParking.Domain.Enums;

namespace SmartParking.Domain.DomainModels
{
    public class Vehicle
    {
        public int ID { get; set; }

        public string LicensePlate { get; set; } = "";

        public VehicleType VehicleType { get; set; }
    }
}
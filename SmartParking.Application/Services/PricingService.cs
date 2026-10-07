using SmartParking.Domain.Enums;

namespace SmartParking.Application.Services
{
    public class PricingService
    {
        public decimal Fee(VehicleType vehicleType)
        {
            switch (vehicleType)
            {
                case VehicleType.Motorcycle:
                    return 5000;

                case VehicleType.Car:
                    return 30000;

                default:
                    throw new Exception("Loại xe không hợp lệ");
            }
        }
    }
}
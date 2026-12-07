using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

namespace SmartParking.Application.Interfaces
{
    public interface IParkingSlotRepository
    {
        void Add(ParkingSlot slot);

        void Update(ParkingSlot slot);

        List<ParkingSlot> GetAll();

        ParkingSlot? GetById(int id);

        ParkingSlot? GetBySlotNumber(
            string slotNumber
        );

        ParkingSlot? GetAvailableSlot(
            VehicleType vehicleType
        );
    }
}
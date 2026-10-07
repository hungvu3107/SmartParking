using SmartParking.Domain.DomainModels;

namespace SmartParking.Application.Interfaces
{
    public interface IParkingSlotRepository
    {
        void Add(ParkingSlot slot);
        void Update(ParkingSlot slot);

        List<ParkingSlot> GetAll();

        ParkingSlot? GetById(int id);

        ParkingSlot? GetBySlotNumber(string slotNumber);

        ParkingSlot? GetAvailableSlot();
    }
}
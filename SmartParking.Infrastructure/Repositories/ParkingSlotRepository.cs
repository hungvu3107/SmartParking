using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

namespace SmartParking.Infrastructure.Repositories
{
    public class ParkingSlotRepository : IParkingSlotRepository
    {
        private readonly List<ParkingSlot> _slots = new();

        public void Add(ParkingSlot slot)
        {
            if (GetById(slot.ID) != null)
            {
                throw new Exception(
                    $"ParkingSlot ID {slot.ID} đã tồn tại"
                );
            }

            if (GetBySlotNumber(slot.SlotNumber) != null)
            {
                throw new Exception(
                    $"Chỗ đỗ {slot.SlotNumber} đã tồn tại"
                );
            }

            _slots.Add(slot);
        }

        public void Update(ParkingSlot slot)
        {
            var existingSlot = GetById(slot.ID);

            if (existingSlot == null)
            {
                throw new Exception("Không tìm thấy chỗ đỗ");
            }

            existingSlot.SlotNumber = slot.SlotNumber;
            existingSlot.Status = slot.Status;
        }

        public List<ParkingSlot> GetAll()
        {
            return _slots;
        }

        public ParkingSlot? GetById(int id)
        {
            return _slots.FirstOrDefault(
                s => s.ID == id
            );
        }

        public ParkingSlot? GetBySlotNumber(string slotNumber)
        {
            return _slots.FirstOrDefault(
                s => s.SlotNumber == slotNumber
            );
        }

        public ParkingSlot? GetAvailableSlot()
        {
            return _slots.FirstOrDefault(
                s => s.Status == ParkingSlotStatus.Available
            );
        }
    }
}
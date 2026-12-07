using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

namespace SmartParking.Infrastructure.Repositories
{
    public class ParkingSlotRepository
        : IParkingSlotRepository
    {
        private readonly List<ParkingSlot> _slots =
            new List<ParkingSlot>();


        // ======================================
        // ADD
        // ======================================

        public void Add(
            ParkingSlot slot)
        {
            _slots.Add(slot);
        }


        // ======================================
        // UPDATE
        // ======================================

        public void Update(
            ParkingSlot slot)
        {
            var existingSlot =
                _slots.FirstOrDefault(
                    s => s.ID == slot.ID
                );


            if (existingSlot == null)
            {
                throw new Exception(
                    "Không tìm thấy ParkingSlot cần cập nhật"
                );
            }


            existingSlot.SlotNumber =
                slot.SlotNumber;

            existingSlot.Status =
                slot.Status;

            existingSlot.ParkingAreaID =
                slot.ParkingAreaID;

            existingSlot.VehicleType =
                slot.VehicleType;
        }


        // ======================================
        // GET ALL
        // ======================================

        public List<ParkingSlot> GetAll()
        {
            return _slots.ToList();
        }


        // ======================================
        // GET BY ID
        // ======================================

        public ParkingSlot? GetById(
            int id)
        {
            return _slots
                .FirstOrDefault(
                    s => s.ID == id
                );
        }


        // ======================================
        // GET BY SLOT NUMBER
        // ======================================

        public ParkingSlot? GetBySlotNumber(
            string slotNumber)
        {
            return _slots
                .FirstOrDefault(
                    s => s.SlotNumber == slotNumber
                );
        }


        // ======================================
        // GET AVAILABLE SLOT
        // THEO LOẠI XE
        // ======================================

        public ParkingSlot? GetAvailableSlot(
            VehicleType vehicleType)
        {
            return _slots
                .FirstOrDefault(
                    s =>
                        s.Status ==
                            ParkingSlotStatus.Available
                        &&
                        s.VehicleType ==
                            vehicleType
                );
        }
    }
}
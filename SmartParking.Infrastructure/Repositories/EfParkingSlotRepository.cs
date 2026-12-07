using SmartParking.Application.Interfaces;

using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

using SmartParking.Infrastructure.Data;


namespace SmartParking.Infrastructure.Repositories
{
    public class EfParkingSlotRepository
        : IParkingSlotRepository
    {
        private readonly SmartParkingDbContext _context;


        // ======================================
        // CONSTRUCTOR
        // ======================================

        public EfParkingSlotRepository(
            SmartParkingDbContext context)
        {
            _context = context;
        }


        // ======================================
        // ADD
        // ======================================

        public void Add(
            ParkingSlot slot)
        {
            _context.ParkingSlots.Add(
                slot
            );

            _context.SaveChanges();
        }


        // ======================================
        // UPDATE
        // ======================================

        public void Update(
            ParkingSlot slot)
        {
            var existingSlot =
                _context.ParkingSlots
                    .FirstOrDefault(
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


            _context.SaveChanges();
        }


        // ======================================
        // GET ALL
        // ======================================

        public List<ParkingSlot> GetAll()
        {
            return _context
                .ParkingSlots
                .ToList();
        }


        // ======================================
        // GET BY ID
        // ======================================

        public ParkingSlot? GetById(
            int id)
        {
            return _context
                .ParkingSlots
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
            return _context
                .ParkingSlots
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
            return _context
                .ParkingSlots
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
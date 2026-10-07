using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;
using SmartParking.Infrastructure.Data;

namespace SmartParking.Infrastructure.Repositories
{
    public class EfParkingSlotRepository : IParkingSlotRepository
    {
        private readonly SmartParkingDbContext _db;

        public EfParkingSlotRepository(SmartParkingDbContext db)
        {
            _db = db;
        }

        public void Add(ParkingSlot slot)
        {
            _db.ParkingSlots.Add(slot);
            _db.SaveChanges();
        }

        public void Update(ParkingSlot slot)
        {
            _db.ParkingSlots.Update(slot);
            _db.SaveChanges();
        }

        public List<ParkingSlot> GetAll()
        {
            return _db.ParkingSlots.ToList();
        }

        public ParkingSlot? GetById(int id)
        {
            return _db.ParkingSlots
                .FirstOrDefault(s => s.ID == id);
        }

        public ParkingSlot? GetBySlotNumber(string slotNumber)
        {
            return _db.ParkingSlots
                .FirstOrDefault(s => s.SlotNumber == slotNumber);
        }

        public ParkingSlot? GetAvailableSlot()
        {
            return _db.ParkingSlots
                .FirstOrDefault(
                    s => s.Status == ParkingSlotStatus.Available
                );
        }
    }
}
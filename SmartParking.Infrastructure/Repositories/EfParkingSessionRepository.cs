using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;
using SmartParking.Infrastructure.Data;

namespace SmartParking.Infrastructure.Repositories
{
    public class EfParkingSessionRepository : IParkingSessionRepository
    {
        private readonly SmartParkingDbContext _db;

        public EfParkingSessionRepository(
            SmartParkingDbContext db)
        {
            _db = db;
        }

        public void Add(ParkingSession session)
        {
            _db.ParkingSessions.Add(session);
            _db.SaveChanges();
        }

        public void Update(ParkingSession session)
        {
            _db.ParkingSessions.Update(session);
            _db.SaveChanges();
        }

        public List<ParkingSession> GetAll()
        {
            return _db.ParkingSessions.ToList();
        }

        public ParkingSession? GetActiveSessionByVehicleId(
            int vehicleId)
        {
            return _db.ParkingSessions
                .FirstOrDefault(
                    s => s.VehicleID == vehicleId &&
                         s.Status == ParkingSessionStatus.Active
                );
        }
    }
}
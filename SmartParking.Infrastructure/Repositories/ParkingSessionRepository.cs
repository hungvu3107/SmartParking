using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;
using SmartParking.Application.Interfaces;

namespace SmartParking.Infrastructure.Repositories
{
    public class ParkingSessionRepository : IParkingSessionRepository
    {
        private readonly List<ParkingSession> _sessions = new();

        public void Add(ParkingSession session)
        {
            _sessions.Add(session);
        }
        public void Update(ParkingSession session)
{
    var existingSession =
        _sessions.FirstOrDefault(s => s.ID == session.ID);

    if (existingSession == null)
    {
        throw new Exception("Không tìm thấy ParkingSession");
    }

    existingSession.VehicleID = session.VehicleID;
    existingSession.ParkingSlot = session.ParkingSlot;
    existingSession.EntryTime = session.EntryTime;
    existingSession.ExitTime = session.ExitTime;
    existingSession.Fee = session.Fee;
    existingSession.Status = session.Status;
}

        public List<ParkingSession> GetAll()
        {
            return _sessions;
        }

        public ParkingSession? GetActiveSessionByVehicleId(int vehicleId)
        {
            return _sessions.FirstOrDefault(
                s => s.VehicleID == vehicleId &&
                     s.Status == ParkingSessionStatus.Active
            );
        }
    }
}
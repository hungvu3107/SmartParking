using SmartParking.Domain.DomainModels;

namespace SmartParking.Application.Interfaces
{
    public interface IParkingSessionRepository
    {
        void Add(ParkingSession session);

        void Update(ParkingSession session);

        List<ParkingSession> GetAll();

        ParkingSession? GetActiveSessionByVehicleId(int vehicleId);
    }
}
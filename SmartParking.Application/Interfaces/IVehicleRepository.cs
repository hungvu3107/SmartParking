using SmartParking.Domain.DomainModels;

namespace SmartParking.Application.Interfaces
{
    public interface IVehicleRepository
    {
        void Add(Vehicle vehicle);

        List<Vehicle> GetAll();

        Vehicle? GetById(int id);

        Vehicle? GetByLicensePlate(string licensePlate);
    }
}
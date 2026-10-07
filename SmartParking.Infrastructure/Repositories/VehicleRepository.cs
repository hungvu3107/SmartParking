using SmartParking.Domain.DomainModels;
using SmartParking.Application.Interfaces;

namespace SmartParking.Infrastructure.Repositories
{
    public class VehicleRepository : IVehicleRepository
    {
        private readonly List<Vehicle> _vehicles = new();

        public void Add(Vehicle vehicle)
        {
            _vehicles.Add(vehicle);
        }

        public List<Vehicle> GetAll()
        {
            return _vehicles;
        }

        public Vehicle? GetById(int id)
        {
            return _vehicles.FirstOrDefault(v => v.ID == id);
        }

        public Vehicle? GetByLicensePlate(string licensePlate)
        {
            return _vehicles.FirstOrDefault(
                v => v.LicensePlate == licensePlate
            );
        }
    }
}
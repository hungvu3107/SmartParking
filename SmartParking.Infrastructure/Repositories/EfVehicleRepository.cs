using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Infrastructure.Data;

namespace SmartParking.Infrastructure.Repositories
{
    public class EfVehicleRepository : IVehicleRepository
    {
        private readonly SmartParkingDbContext _db;

        public EfVehicleRepository(SmartParkingDbContext db)
        {
            _db = db;
        }

        public void Add(Vehicle vehicle)
        {
            _db.Vehicles.Add(vehicle);
            _db.SaveChanges();
        }

        public List<Vehicle> GetAll()
        {
            return _db.Vehicles.ToList();
        }

        public Vehicle? GetById(int id)
        {
            return _db.Vehicles
                .FirstOrDefault(v => v.ID == id);
        }

        public Vehicle? GetByLicensePlate(string licensePlate)
        {
            return _db.Vehicles
                .FirstOrDefault(v => v.LicensePlate == licensePlate);
        }
    }
}
using SmartParking.Domain.DomainModels;

namespace SmartParking.Application.Interfaces
{
    public interface IParkingAreaRepository
    {
        void Add(ParkingArea area);

        void Update(ParkingArea area);

        List<ParkingArea> GetAll();

        ParkingArea? GetById(int id);

        ParkingArea? GetByName(string areaName);
    }
}
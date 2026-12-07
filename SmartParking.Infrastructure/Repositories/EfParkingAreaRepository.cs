using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Infrastructure.Data;

namespace SmartParking.Infrastructure.Repositories
{
    public class EfParkingAreaRepository
        : IParkingAreaRepository
    {
        private readonly SmartParkingDbContext _context;


        public EfParkingAreaRepository(
            SmartParkingDbContext context)
        {
            _context = context;
        }


        // ======================================
        // ADD
        // ======================================

        public void Add(
            ParkingArea area)
        {
            _context.ParkingAreas.Add(
                area
            );

            _context.SaveChanges();
        }


        // ======================================
        // UPDATE
        // ======================================

        public void Update(
            ParkingArea area)
        {
            var existingArea =
                _context.ParkingAreas
                    .FirstOrDefault(
                        a => a.ID == area.ID
                    );


            if (existingArea == null)
            {
                throw new Exception(
                    "Không tìm thấy ParkingArea cần cập nhật"
                );
            }


            existingArea.AreaName =
                area.AreaName;

            existingArea.Description =
                area.Description;

            existingArea.IsActive =
                area.IsActive;


            _context.SaveChanges();
        }


        // ======================================
        // GET ALL
        // ======================================

        public List<ParkingArea> GetAll()
        {
            return _context
                .ParkingAreas
                .ToList();
        }


        // ======================================
        // GET BY ID
        // ======================================

        public ParkingArea? GetById(
            int id)
        {
            return _context
                .ParkingAreas
                .FirstOrDefault(
                    a => a.ID == id
                );
        }


        // ======================================
        // GET BY NAME
        // ======================================

        public ParkingArea? GetByName(
            string areaName)
        {
            return _context
                .ParkingAreas
                .FirstOrDefault(
                    a => a.AreaName == areaName
                );
        }
    }
}
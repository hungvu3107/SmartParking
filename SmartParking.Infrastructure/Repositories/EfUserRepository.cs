using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Infrastructure.Data;

namespace SmartParking.Infrastructure.Repositories
{
    public class EfUserRepository
        : IUserRepository
    {
        private readonly SmartParkingDbContext _context;


        // ======================================
        // CONSTRUCTOR
        // ======================================

        public EfUserRepository(
            SmartParkingDbContext context)
        {
            _context = context;
        }


        // ======================================
        // ADD
        // ======================================

        public void Add(
            User user)
        {
            _context.Users.Add(
                user
            );

            _context.SaveChanges();
        }


        // ======================================
        // UPDATE
        // ======================================

        public void Update(
            User user)
        {
            var existingUser =
                _context.Users
                    .FirstOrDefault(
                        u => u.ID == user.ID
                    );


            if (existingUser == null)
            {
                throw new Exception(
                    "Không tìm thấy User cần cập nhật"
                );
            }


            existingUser.Username =
                user.Username;

            existingUser.PasswordHash =
                user.PasswordHash;

            existingUser.FullName =
                user.FullName;

            existingUser.Role =
                user.Role;

            existingUser.IsActive =
                user.IsActive;


            _context.SaveChanges();
        }


        // ======================================
        // GET ALL
        // ======================================

        public List<User> GetAll()
        {
            return _context
                .Users
                .ToList();
        }


        // ======================================
        // GET BY ID
        // ======================================

        public User? GetById(
            int id)
        {
            return _context
                .Users
                .FirstOrDefault(
                    u => u.ID == id
                );
        }


        // ======================================
        // GET BY USERNAME
        // ======================================

        public User? GetByUsername(
            string username)
        {
            return _context
                .Users
                .FirstOrDefault(
                    u => u.Username == username
                );
        }
    }
}
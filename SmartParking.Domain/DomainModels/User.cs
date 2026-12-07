using SmartParking.Domain.Enums;

namespace SmartParking.Domain.DomainModels
{
    public class User
    {
        public int ID { get; set; }

        public string Username { get; set; } = "";

        public string PasswordHash { get; set; } = "";

        public string FullName { get; set; } = "";

        public UserRole Role { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
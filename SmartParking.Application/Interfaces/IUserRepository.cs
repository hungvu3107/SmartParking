using SmartParking.Domain.DomainModels;

namespace SmartParking.Application.Interfaces
{
    public interface IUserRepository
    {
        void Add(User user);

        void Update(User user);

        List<User> GetAll();

        User? GetById(int id);

        User? GetByUsername(string username);
    }
}
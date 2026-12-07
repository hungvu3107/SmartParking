using SmartParking.Domain.DomainModels;

namespace SmartParking.Application.Interfaces
{
    public interface IPaymentRepository
    {
        void Add(Payment payment);

        void Update(Payment payment);

        List<Payment> GetAll();

        Payment? GetById(int id);

        Payment? GetByParkingSessionId(
            int parkingSessionId
        );
    }
}
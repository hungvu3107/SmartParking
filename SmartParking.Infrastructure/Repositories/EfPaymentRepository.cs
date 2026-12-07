using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Infrastructure.Data;

namespace SmartParking.Infrastructure.Repositories
{
    public class EfPaymentRepository
        : IPaymentRepository
    {
        private readonly SmartParkingDbContext _context;


        // ======================================
        // CONSTRUCTOR
        // ======================================

        public EfPaymentRepository(
            SmartParkingDbContext context)
        {
            _context = context;
        }


        // ======================================
        // ADD
        // ======================================

        public void Add(
            Payment payment)
        {
            _context.Payments.Add(
                payment
            );

            _context.SaveChanges();
        }


        // ======================================
        // UPDATE
        // ======================================

        public void Update(
            Payment payment)
        {
            var existingPayment =
                _context.Payments
                    .FirstOrDefault(
                        p => p.ID == payment.ID
                    );


            if (existingPayment == null)
            {
                throw new Exception(
                    "Không tìm thấy Payment cần cập nhật"
                );
            }


            existingPayment.ParkingSessionID =
                payment.ParkingSessionID;

            existingPayment.Amount =
                payment.Amount;

            existingPayment.PaymentTime =
                payment.PaymentTime;

            existingPayment.Status =
                payment.Status;


            _context.SaveChanges();
        }


        // ======================================
        // GET ALL
        // ======================================

        public List<Payment> GetAll()
        {
            return _context
                .Payments
                .ToList();
        }


        // ======================================
        // GET BY ID
        // ======================================

        public Payment? GetById(
            int id)
        {
            return _context
                .Payments
                .FirstOrDefault(
                    p => p.ID == id
                );
        }


        // ======================================
        // GET BY PARKING SESSION ID
        // ======================================

        public Payment? GetByParkingSessionId(
            int parkingSessionId)
        {
            return _context
                .Payments
                .FirstOrDefault(
                    p =>
                        p.ParkingSessionID ==
                        parkingSessionId
                );
        }
    }
}
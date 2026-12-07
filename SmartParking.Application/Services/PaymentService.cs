using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

namespace SmartParking.Application.Services
{
    public class PaymentService
    {
        private readonly IPaymentRepository _paymentRepository;


        // ======================================
        // CONSTRUCTOR
        // ======================================

        public PaymentService(
            IPaymentRepository paymentRepository)
        {
            _paymentRepository =
                paymentRepository;
        }


        // ======================================
        // CREATE PAYMENT
        // ======================================

        public Payment CreatePayment(
            ParkingSession session)
        {
            // Chỉ tạo Payment sau khi xe đã checkout
            if (session.Status !=
                ParkingSessionStatus.Completed)
            {
                throw new Exception(
                    "ParkingSession chưa hoàn thành"
                );
            }


            // Kiểm tra session đã có Payment chưa
            var existingPayment =
                _paymentRepository
                    .GetByParkingSessionId(
                        session.ID
                    );


            if (existingPayment != null)
            {
                throw new Exception(
                    "ParkingSession này đã có Payment"
                );
            }


            // Tạo Payment mới
            var payment =
                new Payment
                {
                    ParkingSessionID =
                        session.ID,

                    Amount =
                        session.Fee,

                    PaymentTime =
                        null,

                    Status =
                        PaymentStatus.Pending
                };


            _paymentRepository.Add(
                payment
            );


            return payment;
        }


        // ======================================
        // PAY
        // ======================================

        public Payment Pay(
            int paymentId)
        {
            var payment =
                _paymentRepository
                    .GetById(
                        paymentId
                    );


            if (payment == null)
            {
                throw new Exception(
                    "Không tìm thấy Payment"
                );
            }


            if (payment.Status ==
                PaymentStatus.Paid)
            {
                throw new Exception(
                    "Payment đã được thanh toán"
                );
            }


            if (payment.Status ==
                PaymentStatus.Cancelled)
            {
                throw new Exception(
                    "Payment đã bị hủy"
                );
            }


            payment.Status =
                PaymentStatus.Paid;


            payment.PaymentTime =
                DateTime.Now;


            _paymentRepository.Update(
                payment
            );


            return payment;
        }


        // ======================================
        // CANCEL PAYMENT
        // ======================================

        public Payment Cancel(
            int paymentId)
        {
            var payment =
                _paymentRepository
                    .GetById(
                        paymentId
                    );


            if (payment == null)
            {
                throw new Exception(
                    "Không tìm thấy Payment"
                );
            }


            if (payment.Status ==
                PaymentStatus.Paid)
            {
                throw new Exception(
                    "Payment đã thanh toán nên không thể hủy"
                );
            }


            payment.Status =
                PaymentStatus.Cancelled;


            payment.PaymentTime =
                null;


            _paymentRepository.Update(
                payment
            );


            return payment;
        }
    }
}
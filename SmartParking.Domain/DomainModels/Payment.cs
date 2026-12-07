using System;

using SmartParking.Domain.Enums;

namespace SmartParking.Domain.DomainModels
{
    public class Payment
    {
        public int ID
        {
            get;
            set;
        }


        public int ParkingSessionID
        {
            get;
            set;
        }


        public decimal Amount
        {
            get;
            set;
        }


        // Pending chưa thanh toán nên phải được phép NULL.
        public DateTime? PaymentTime
        {
            get;
            set;
        }


        public PaymentStatus Status
        {
            get;
            set;
        }
    }
}
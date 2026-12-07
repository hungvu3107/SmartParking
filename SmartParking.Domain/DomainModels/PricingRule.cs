using System;

using SmartParking.Domain.Enums;

namespace SmartParking.Domain.DomainModels
{
    public class PricingRule
    {
        public int ID
        {
            get;
            set;
        }


        public VehicleType VehicleType
        {
            get;
            set;
        }


        // Phí gửi và lấy xe trong cùng ngày
        public decimal DayFee
        {
            get;
            set;
        }


        // Phí cho MỖI đêm
        public decimal OvernightFee
        {
            get;
            set;
        }


        public bool IsActive
        {
            get;
            set;
        } = true;


        // =====================================================
        // CALCULATE FEE
        // =====================================================

        public decimal CalculateFee(
            DateTime entryTime,
            DateTime exitTime)
        {
            // =================================================
            // VALIDATION
            // =================================================

            if (exitTime < entryTime)
            {
                throw new ArgumentException(
                    "Thời gian ra không thể nhỏ hơn thời gian vào."
                );
            }


            // =================================================
            // SỐ ĐÊM ĐÃ QUA
            //
            // Ví dụ:
            //
            // 10/10 -> 10/10 = 0 đêm
            // 10/10 -> 11/10 = 1 đêm
            // 10/10 -> 12/10 = 2 đêm
            // 10/10 -> 13/10 = 3 đêm
            // =================================================

            int overnightCount =
                (exitTime.Date - entryTime.Date).Days;


            // =================================================
            // CÙNG NGÀY
            // =================================================

            if (overnightCount <= 0)
            {
                return DayFee;
            }


            // =================================================
            // QUA ĐÊM
            //
            // Qua bao nhiêu đêm
            // => nhân phí qua đêm bấy nhiêu lần
            // =================================================

            return OvernightFee *
                   overnightCount;
        }
    }
}
using System;

using SmartParking.Domain.Enums;

namespace SmartParking.Application.Services
{
    public class PricingService
    {
        // =====================================================
        // MOTORCYCLE PRICE
        // =====================================================

        private const decimal MotorcycleDayFee =
            5000;


        private const decimal MotorcycleOvernightFee =
            10000;


        // =====================================================
        // CAR PRICE
        // =====================================================

        private const decimal CarDayFee =
            30000;


        private const decimal CarOvernightFee =
            60000;


        // =====================================================
        // CALCULATE FEE
        // =====================================================

        public decimal Fee(
            VehicleType vehicleType,
            DateTime entryTime,
            DateTime exitTime)
        {
            // =================================================
            // VALIDATION
            // =================================================

            if (exitTime <
                entryTime)
            {
                throw new ArgumentException(
                    "Thời gian ra không thể nhỏ hơn thời gian vào."
                );
            }


            // =================================================
            // NUMBER OF NIGHTS
            //
            // 10/10 -> 10/10 = 0 đêm
            // 10/10 -> 11/10 = 1 đêm
            // 10/10 -> 12/10 = 2 đêm
            // 10/10 -> 13/10 = 3 đêm
            // =================================================

            int overnightCount =
                (
                    exitTime.Date -
                    entryTime.Date
                )
                .Days;


            // =================================================
            // MOTORCYCLE
            // =================================================

            if (vehicleType ==
                VehicleType.Motorcycle)
            {
                // CÙNG NGÀY

                if (overnightCount <= 0)
                {
                    return MotorcycleDayFee;
                }


                // QUA ĐÊM

                return
                    MotorcycleOvernightFee *
                    overnightCount;
            }


            // =================================================
            // CAR
            // =================================================

            if (vehicleType ==
                VehicleType.Car)
            {
                // CÙNG NGÀY

                if (overnightCount <= 0)
                {
                    return CarDayFee;
                }


                // QUA ĐÊM

                return
                    CarOvernightFee *
                    overnightCount;
            }


            // =================================================
            // UNKNOWN TYPE
            // =================================================

            throw new InvalidOperationException(
                "Loại phương tiện không được hỗ trợ."
            );
        }
    }
}
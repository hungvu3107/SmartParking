using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;
using SmartParking.Infrastructure.Data;

namespace SmartParking.DesktopApp
{
    internal static class MqttExitProcessor
    {
        // =====================================================
        // JSON OPTIONS
        // =====================================================

        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive =
                    true,

                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase
            };


        // =====================================================
        // PROCESS EXIT REQUEST
        // =====================================================

        public static async Task<string> ProcessAsync(
            string payload)
        {
            try
            {
                ExitRequest? request =
                    JsonSerializer.Deserialize<ExitRequest>(
                        payload,
                        JsonOptions
                    );


                if (request ==
                    null)
                {
                    return CreateErrorResult(
                        null,
                        "Dữ liệu yêu cầu xe ra không hợp lệ."
                    );
                }


                string licensePlate =
                    NormalizeLicensePlate(
                        request.LicensePlate
                    );


                if (string.IsNullOrWhiteSpace(
                        licensePlate
                    ))
                {
                    return CreateErrorResult(
                        null,
                        "Biển số xe không hợp lệ."
                    );
                }


                return await ProcessVehicleExitAsync(
                    licensePlate
                );
            }
            catch (Exception ex)
            {
                return CreateErrorResult(
                    null,
                    "Lỗi hệ thống khi xe ra: "
                    +
                    ex.GetBaseException().Message
                );
            }
        }


        // =====================================================
        // PROCESS VEHICLE EXIT
        // =====================================================

        private static async Task<string> ProcessVehicleExitAsync(
            string licensePlate)
        {
            try
            {
                using SmartParkingDbContext db =
                    new SmartParkingDbContext();


                // =================================================
                // VEHICLE
                // =================================================

                Vehicle? vehicle =
                    await db.Vehicles
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            item =>
                                item.LicensePlate ==
                                licensePlate
                        );


                if (vehicle ==
                    null)
                {
                    return CreateErrorResult(
                        licensePlate,
                        "Không tìm thấy phương tiện này."
                    );
                }


                // =================================================
                // ACTIVE SESSION
                // =================================================

                ParkingSession? session =
                    await db.ParkingSessions
                        .Where(
                            item =>
                                item.VehicleID ==
                                vehicle.ID
                                &&
                                item.Status ==
                                ParkingSessionStatus.Active
                        )
                        .OrderByDescending(
                            item =>
                                item.EntryTime
                        )
                        .FirstOrDefaultAsync();


                // =================================================
                // NO ACTIVE SESSION
                // =================================================
                //
                // Có thể đây là request MQTT bị gửi lặp ngay sau khi
                // request đầu tiên đã hoàn thành.
                //
                // Nếu phiên vừa hoàn tất trong thời gian rất gần,
                // trả lại kết quả cũ thay vì tạo thêm hóa đơn.
                //
                // =================================================

                if (session ==
                    null)
                {
                    return await TryReturnRecentCompletedResultAsync(
                        db,
                        vehicle
                    );
                }


                // =================================================
                // SLOT
                // =================================================

                ParkingSlot? slot =
                    await db.ParkingSlots
                        .FirstOrDefaultAsync(
                            item =>
                                item.ID ==
                                session.ParkingSlot
                        );


                DateTime exitTime =
                    DateTime.Now;


                decimal fee =
                    CalculateFee(
                        vehicle.VehicleType,
                        session.EntryTime,
                        exitTime
                    );


                // =================================================
                // EXISTING PAYMENT
                // =================================================
                //
                // Nếu somehow đã tồn tại Payment cho session này,
                // tuyệt đối không tạo Payment thứ hai.
                //
                // =================================================

                Payment? payment =
                    await db.Payments
                        .FirstOrDefaultAsync(
                            item =>
                                item.ParkingSessionID ==
                                session.ID
                        );


                // =================================================
                // COMPLETE SESSION
                // =================================================

                session.ExitTime =
                    exitTime;


                session.Fee =
                    fee;


                session.Status =
                    ParkingSessionStatus.Completed;


                if (slot !=
                    null)
                {
                    slot.Status =
                        ParkingSlotStatus.Available;
                }


                // =================================================
                // CREATE PAYMENT ONCE
                // =================================================

                if (payment ==
                    null)
                {
                    payment =
                        new Payment
                        {
                            ParkingSessionID =
                                session.ID,

                            Amount =
                                fee,

                            PaymentTime =
                                null,

                            Status =
                                PaymentStatus.Pending
                        };


                    db.Payments.Add(
                        payment
                    );
                }
                else
                {
                    // Nếu Payment đã tồn tại,
                    // chỉ đồng bộ số tiền.

                    payment.Amount =
                        fee;
                }


                // =================================================
                // SAVE
                // =================================================

                try
                {
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    // =============================================
                    // Có thể 2 request MQTT cùng tới gần như đồng
                    // thời.
                    //
                    // Unique index ParkingSessionID sẽ chặn request
                    // thứ hai.
                    //
                    // Ta đọc lại dữ liệu vừa được request đầu tiên
                    // hoàn tất và trả về kết quả bình thường.
                    // =============================================

                    return await TryReturnCompletedAfterConflictAsync(
                        vehicle.ID,
                        licensePlate
                    );
                }


                // =================================================
                // SUCCESS RESULT
                // =================================================

                ExitResult result =
                    new ExitResult
                    {
                        Success =
                            true,

                        LicensePlate =
                            vehicle.LicensePlate,

                        VehicleType =
                            vehicle.VehicleType.ToString(),

                        Slot =
                            slot?.SlotNumber,

                        SessionId =
                            session.ID,

                        EntryTime =
                            session.EntryTime,

                        ExitTime =
                            exitTime,

                        Fee =
                            fee,

                        PaymentStatus =
                            payment.Status.ToString(),

                        Message =
                            $"Xe {vehicle.LicensePlate} đã ra bãi. " +
                            $"Phí gửi xe: {fee:N0} VNĐ. " +
                            "Hóa đơn đang chờ thanh toán."
                    };


                return Serialize(
                    result
                );
            }
            catch (Exception ex)
            {
                return CreateErrorResult(
                    licensePlate,
                    "Lỗi hệ thống khi xe ra: "
                    +
                    ex.GetBaseException().Message
                );
            }
        }


        // =====================================================
        // DUPLICATE REQUEST
        // =====================================================

        private static async Task<string> TryReturnRecentCompletedResultAsync(
            SmartParkingDbContext db,
            Vehicle vehicle)
        {
            DateTime duplicateWindow =
                DateTime.Now.AddMinutes(
                    -2
                );


            ParkingSession? recentSession =
                await db.ParkingSessions
                    .AsNoTracking()
                    .Where(
                        item =>
                            item.VehicleID ==
                            vehicle.ID
                            &&
                            item.Status ==
                            ParkingSessionStatus.Completed
                            &&
                            item.ExitTime !=
                            null
                            &&
                            item.ExitTime >=
                            duplicateWindow
                    )
                    .OrderByDescending(
                        item =>
                            item.ExitTime
                    )
                    .FirstOrDefaultAsync();


            if (recentSession ==
                null)
            {
                return CreateErrorResult(
                    vehicle.LicensePlate,
                    "Phương tiện này hiện không có lượt gửi đang hoạt động."
                );
            }


            ParkingSlot? slot =
                await db.ParkingSlots
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        item =>
                            item.ID ==
                            recentSession.ParkingSlot
                    );


            Payment? payment =
                await db.Payments
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        item =>
                            item.ParkingSessionID ==
                            recentSession.ID
                    );


            ExitResult result =
                new ExitResult
                    {
                        Success =
                            true,

                        LicensePlate =
                            vehicle.LicensePlate,

                        VehicleType =
                            vehicle.VehicleType.ToString(),

                        Slot =
                            slot?.SlotNumber,

                        SessionId =
                            recentSession.ID,

                        EntryTime =
                            recentSession.EntryTime,

                        ExitTime =
                            recentSession.ExitTime,

                        Fee =
                            recentSession.Fee,

                        PaymentStatus =
                            payment?.Status.ToString()
                            ??
                            PaymentStatus.Pending.ToString(),

                        Message =
                            "Yêu cầu xe ra này đã được xử lý trước đó. " +
                            "Không tạo thêm hóa đơn."
                    };


            return Serialize(
                result
            );
        }


        // =====================================================
        // CONCURRENT CONFLICT
        // =====================================================

        private static async Task<string> TryReturnCompletedAfterConflictAsync(
            int vehicleId,
            string licensePlate)
        {
            try
            {
                using SmartParkingDbContext db =
                    new SmartParkingDbContext();


                ParkingSession? session =
                    await db.ParkingSessions
                        .AsNoTracking()
                        .Where(
                            item =>
                                item.VehicleID ==
                                vehicleId
                                &&
                                item.Status ==
                                ParkingSessionStatus.Completed
                        )
                        .OrderByDescending(
                            item =>
                                item.ExitTime
                        )
                        .FirstOrDefaultAsync();


                if (session ==
                    null)
                {
                    return CreateErrorResult(
                        licensePlate,
                        "Yêu cầu xe ra đã được xử lý đồng thời. " +
                        "Vui lòng làm mới dữ liệu."
                    );
                }


                Vehicle? vehicle =
                    await db.Vehicles
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            item =>
                                item.ID ==
                                vehicleId
                        );


                ParkingSlot? slot =
                    await db.ParkingSlots
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            item =>
                                item.ID ==
                                session.ParkingSlot
                        );


                Payment? payment =
                    await db.Payments
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            item =>
                                item.ParkingSessionID ==
                                session.ID
                        );


                ExitResult result =
                    new ExitResult
                    {
                        Success =
                            true,

                        LicensePlate =
                            vehicle?.LicensePlate
                            ??
                            licensePlate,

                        VehicleType =
                            vehicle?.VehicleType.ToString(),

                        Slot =
                            slot?.SlotNumber,

                        SessionId =
                            session.ID,

                        EntryTime =
                            session.EntryTime,

                        ExitTime =
                            session.ExitTime,

                        Fee =
                            session.Fee,

                        PaymentStatus =
                            payment?.Status.ToString()
                            ??
                            PaymentStatus.Pending.ToString(),

                        Message =
                            "Yêu cầu xe ra đã được xử lý. " +
                            "Không tạo thêm hóa đơn."
                    };


                return Serialize(
                    result
                );
            }
            catch (Exception ex)
            {
                return CreateErrorResult(
                    licensePlate,
                    "Lỗi kiểm tra kết quả xe ra: "
                    +
                    ex.GetBaseException().Message
                );
            }
        }


        // =====================================================
        // CALCULATE FEE
        // =====================================================

        private static decimal CalculateFee(
            VehicleType vehicleType,
            DateTime entryTime,
            DateTime exitTime)
        {
            if (exitTime <
                entryTime)
            {
                throw new InvalidOperationException(
                    "Thời gian ra không thể nhỏ hơn thời gian vào."
                );
            }


            int nights =
                (
                    exitTime.Date -
                    entryTime.Date
                )
                .Days;


            if (vehicleType ==
                VehicleType.Motorcycle)
            {
                return nights ==
                       0
                    ? 5000m
                    : nights *
                      10000m;
            }


            return nights ==
                   0
                ? 30000m
                : nights *
                  60000m;
        }


        // =====================================================
        // HELPERS
        // =====================================================

        private static string NormalizeLicensePlate(
            string? value)
        {
            return (
                value
                ??
                string.Empty
            )
            .Trim()
            .Replace(
                " ",
                string.Empty
            )
            .ToUpperInvariant();
        }


        private static string Serialize(
            ExitResult result)
        {
            return JsonSerializer.Serialize(
                result,
                JsonOptions
            );
        }


        private static string CreateErrorResult(
            string? licensePlate,
            string message)
        {
            ExitResult result =
                new ExitResult
                    {
                        Success =
                            false,

                        LicensePlate =
                            licensePlate,

                        VehicleType =
                            null,

                        Slot =
                            null,

                        SessionId =
                            null,

                        EntryTime =
                            null,

                        ExitTime =
                            null,

                        Fee =
                            null,

                        PaymentStatus =
                            null,

                        Message =
                            message
                    };


            return Serialize(
                result
            );
        }


        // =====================================================
        // REQUEST
        // =====================================================

        private sealed class ExitRequest
        {
            public string LicensePlate
            {
                get;
                set;
            } = string.Empty;
        }


        // =====================================================
        // RESPONSE
        // =====================================================

        private sealed class ExitResult
        {
            public bool Success
            {
                get;
                set;
            }


            public string? LicensePlate
            {
                get;
                set;
            }


            public string? VehicleType
            {
                get;
                set;
            }


            public string? Slot
            {
                get;
                set;
            }


            public int? SessionId
            {
                get;
                set;
            }


            public DateTime? EntryTime
            {
                get;
                set;
            }


            public DateTime? ExitTime
            {
                get;
                set;
            }


            public decimal? Fee
            {
                get;
                set;
            }


            public string? PaymentStatus
            {
                get;
                set;
            }


            public string Message
            {
                get;
                set;
            } = string.Empty;
        }
    }
}
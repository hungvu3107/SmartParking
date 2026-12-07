using System;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SmartParking.Application.Services;

using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

using SmartParking.Infrastructure.Data;
using SmartParking.Infrastructure.Repositories;

namespace SmartParking.DesktopApp.Services
{
    public sealed class MqttParkingHandler
    {
        // =====================================================
        // JSON OPTIONS
        // =====================================================

        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,

                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase,

                Encoder =
                    JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };


        // =====================================================
        // OPERATION LOCK
        // =====================================================

        private readonly SemaphoreSlim _operationLock =
            new SemaphoreSlim(
                1,
                1
            );


        // =====================================================
        // HANDLE MQTT MESSAGE
        // =====================================================

        public async Task HandleAsync(
            MqttService mqtt,
            string topic,
            string payload)
        {
            // =================================================
            // ENTRY REQUEST
            // =================================================

            if (topic ==
                MqttService.EntryRequestTopic)
            {
                await HandleEntryAsync(
                    mqtt,
                    payload
                );

                return;
            }


            // =================================================
            // EXIT REQUEST
            // =================================================

            if (topic ==
                MqttService.ExitRequestTopic)
            {
                await HandleExitAsync(
                    mqtt,
                    payload
                );

                return;
            }


            // =================================================
            // SLOT SENSOR
            // =================================================

            if (topic.StartsWith(
                    "smartparking/slots/",
                    StringComparison.OrdinalIgnoreCase
                )
                &&
                topic.EndsWith(
                    "/status",
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                await mqtt.PublishAsync(
                    "smartparking/system/ack",
                    $"SLOT MESSAGE RECEIVED | {topic} | {payload}"
                );
            }
        }


        // =====================================================
        // HANDLE ENTRY
        // =====================================================

        private async Task HandleEntryAsync(
            MqttService mqtt,
            string payload)
        {
            await _operationLock.WaitAsync();


            try
            {
                EntryRequest? request;


                // =============================================
                // READ JSON
                // =============================================

                try
                {
                    request =
                        JsonSerializer.Deserialize<EntryRequest>(
                            payload,
                            JsonOptions
                        );
                }
                catch (JsonException)
                {
                    await PublishEntryFailureAsync(
                        mqtt,
                        null,
                        null,
                        "JSON xe vào không hợp lệ."
                    );

                    return;
                }


                if (request ==
                    null)
                {
                    await PublishEntryFailureAsync(
                        mqtt,
                        null,
                        null,
                        "Không đọc được dữ liệu xe vào."
                    );

                    return;
                }


                // =============================================
                // REQUEST ID
                // =============================================

                string? requestId =
                    NormalizeRequestId(
                        request.RequestId
                    );


                if (string.IsNullOrWhiteSpace(
                        requestId
                    ))
                {
                    await PublishEntryFailureAsync(
                        mqtt,
                        null,
                        null,
                        "RequestId xe vào không hợp lệ."
                    );

                    return;
                }


                // =============================================
                // LICENSE PLATE
                // =============================================

                string licensePlate =
                    NormalizeLicensePlate(
                        request.LicensePlate
                        ??
                        string.Empty
                    );


                if (string.IsNullOrWhiteSpace(
                        licensePlate
                    ))
                {
                    await PublishEntryFailureAsync(
                        mqtt,
                        requestId,
                        null,
                        "Biển số xe không được để trống."
                    );

                    return;
                }


                // =============================================
                // VEHICLE TYPE
                // =============================================

                if (!TryParseVehicleType(
                        request.VehicleType,
                        out VehicleType vehicleType
                    ))
                {
                    await PublishEntryFailureAsync(
                        mqtt,
                        requestId,
                        licensePlate,
                        "Loại xe không hợp lệ. " +
                        "Chỉ nhận Motorcycle hoặc Car."
                    );

                    return;
                }


                // =============================================
                // DATABASE
                // =============================================

                using SmartParkingDbContext db =
                    new SmartParkingDbContext();


                // =============================================
                // FIND VEHICLE
                // =============================================

                Vehicle? vehicle =
                    db.Vehicles
                        .FirstOrDefault(
                            item =>
                                item.LicensePlate ==
                                licensePlate
                        );


                // =============================================
                // EXISTING VEHICLE
                // =============================================

                if (vehicle !=
                    null)
                {
                    if (vehicle.VehicleType !=
                        vehicleType)
                    {
                        string existingType =
                            vehicle.VehicleType ==
                            VehicleType.Car
                                ? "Car"
                                : "Motorcycle";


                        await PublishEntryFailureAsync(
                            mqtt,
                            requestId,
                            licensePlate,
                            $"Biển số này đã được lưu là {existingType}."
                        );

                        return;
                    }
                }


                // =============================================
                // CREATE NEW VEHICLE
                // =============================================

                if (vehicle ==
                    null)
                {
                    vehicle =
                        new Vehicle
                        {
                            LicensePlate =
                                licensePlate,

                            VehicleType =
                                vehicleType
                        };


                    db.Vehicles.Add(
                        vehicle
                    );


                    db.SaveChanges();
                }


                // =============================================
                // CREATE PARKING SERVICE
                // =============================================

                ParkingService parkingService =
                    CreateParkingService(
                        db
                    );


                // =============================================
                // CHECK-IN
                // =============================================

                ParkingSession session;


                try
                {
                    session =
                        parkingService.CheckIn(
                            vehicle.ID
                        );
                }
                catch (Exception ex)
                {
                    await PublishEntryFailureAsync(
                        mqtt,
                        requestId,
                        licensePlate,
                        ex.Message
                    );

                    return;
                }


                // =============================================
                // FIND SLOT
                // =============================================

                ParkingSlot? slot =
                    db.ParkingSlots
                        .AsNoTracking()
                        .FirstOrDefault(
                            item =>
                                item.ID ==
                                session.ParkingSlot
                        );


                // =============================================
                // RESULT
                // =============================================

                string slotNumber =
                    slot?.SlotNumber
                    ??
                    session.ParkingSlot.ToString();


                EntryResult result =
                    new EntryResult
                    {
                        RequestId =
                            requestId,

                        Success =
                            true,

                        LicensePlate =
                            licensePlate,

                        VehicleType =
                            vehicleType.ToString(),

                        Slot =
                            slotNumber,

                        SessionId =
                            session.ID,

                        EntryTime =
                            session.EntryTime,

                        Message =
                            $"Xe {licensePlate} đã vào bãi tại vị trí {slotNumber}."
                    };


                string resultJson =
                    JsonSerializer.Serialize(
                        result,
                        JsonOptions
                    );


                // =============================================
                // PUBLISH ENTRY RESULT
                // =============================================

                await mqtt.PublishAsync(
                    MqttService.EntryResultTopic,
                    resultJson
                );
            }
            catch (Exception ex)
            {
                // Nếu lỗi xảy ra ngoài phần parse request,
                // cố gắng lấy requestId trực tiếp từ payload.

                string? requestId =
                    TryGetRequestIdFromPayload(
                        payload
                    );


                await PublishEntryFailureAsync(
                    mqtt,
                    requestId,
                    null,
                    "Lỗi hệ thống khi xe vào: "
                    +
                    ex.GetBaseException().Message
                );
            }
            finally
            {
                _operationLock.Release();
            }
        }


        // =====================================================
        // HANDLE EXIT
        // =====================================================

        private async Task HandleExitAsync(
            MqttService mqtt,
            string payload)
        {
            await _operationLock.WaitAsync();


            try
            {
                ExitRequest? request;


                // =============================================
                // READ JSON
                // =============================================

                try
                {
                    request =
                        JsonSerializer.Deserialize<ExitRequest>(
                            payload,
                            JsonOptions
                        );
                }
                catch (JsonException)
                {
                    await PublishExitFailureAsync(
                        mqtt,
                        null,
                        null,
                        "JSON xe ra không hợp lệ."
                    );

                    return;
                }


                if (request ==
                    null)
                {
                    await PublishExitFailureAsync(
                        mqtt,
                        null,
                        null,
                        "Không đọc được dữ liệu xe ra."
                    );

                    return;
                }


                // =============================================
                // REQUEST ID
                // =============================================

                string? requestId =
                    NormalizeRequestId(
                        request.RequestId
                    );


                if (string.IsNullOrWhiteSpace(
                        requestId
                    ))
                {
                    await PublishExitFailureAsync(
                        mqtt,
                        null,
                        null,
                        "RequestId xe ra không hợp lệ."
                    );

                    return;
                }


                // =============================================
                // LICENSE PLATE
                // =============================================

                string licensePlate =
                    NormalizeLicensePlate(
                        request.LicensePlate
                        ??
                        string.Empty
                    );


                if (string.IsNullOrWhiteSpace(
                        licensePlate
                    ))
                {
                    await PublishExitFailureAsync(
                        mqtt,
                        requestId,
                        null,
                        "Biển số xe không được để trống."
                    );

                    return;
                }


                // =============================================
                // DATABASE
                // =============================================

                using SmartParkingDbContext db =
                    new SmartParkingDbContext();


                // =============================================
                // FIND VEHICLE
                // =============================================

                Vehicle? vehicle =
                    db.Vehicles
                        .FirstOrDefault(
                            item =>
                                item.LicensePlate ==
                                licensePlate
                        );


                if (vehicle ==
                    null)
                {
                    await PublishExitFailureAsync(
                        mqtt,
                        requestId,
                        licensePlate,
                        "Không tìm thấy phương tiện này."
                    );

                    return;
                }


                // =============================================
                // CREATE PARKING SERVICE
                // =============================================

                ParkingService parkingService =
                    CreateParkingService(
                        db
                    );


                // =============================================
                // CHECK-OUT
                // =============================================

                ParkingSession session;


                try
                {
                    session =
                        parkingService.CheckOut(
                            vehicle.ID
                        );
                }
                catch (Exception ex)
                {
                    await PublishExitFailureAsync(
                        mqtt,
                        requestId,
                        licensePlate,
                        ex.Message
                    );

                    return;
                }


                // =============================================
                // FIND SLOT
                // =============================================

                ParkingSlot? slot =
                    db.ParkingSlots
                        .AsNoTracking()
                        .FirstOrDefault(
                            item =>
                                item.ID ==
                                session.ParkingSlot
                        );


                // =============================================
                // PAYMENT
                // =============================================

                Payment? payment =
                    db.Payments
                        .FirstOrDefault(
                            item =>
                                item.ParkingSessionID ==
                                session.ID
                        );


                // =============================================
                // CREATE PAYMENT IF NOT EXISTS
                // =============================================

                if (payment ==
                    null)
                {
                    payment =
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


                    db.Payments.Add(
                        payment
                    );


                    db.SaveChanges();
                }


                // =============================================
                // RESULT
                // =============================================

                string slotNumber =
                    slot?.SlotNumber
                    ??
                    session.ParkingSlot.ToString();


                ExitResult result =
                    new ExitResult
                    {
                        RequestId =
                            requestId,

                        Success =
                            true,

                        LicensePlate =
                            licensePlate,

                        VehicleType =
                            vehicle.VehicleType.ToString(),

                        Slot =
                            slotNumber,

                        SessionId =
                            session.ID,

                        EntryTime =
                            session.EntryTime,

                        ExitTime =
                            session.ExitTime,

                        Fee =
                            session.Fee,

                        PaymentStatus =
                            payment.Status.ToString(),

                        Message =
                            $"Xe {licensePlate} đã ra bãi. " +
                            $"Phí gửi xe: {session.Fee:N0} VNĐ. " +
                            "Hóa đơn đang chờ thanh toán."
                    };


                string resultJson =
                    JsonSerializer.Serialize(
                        result,
                        JsonOptions
                    );


                // =============================================
                // PUBLISH EXIT RESULT
                // =============================================

                await mqtt.PublishAsync(
                    MqttService.ExitResultTopic,
                    resultJson
                );
            }
            catch (Exception ex)
            {
                string? requestId =
                    TryGetRequestIdFromPayload(
                        payload
                    );


                await PublishExitFailureAsync(
                    mqtt,
                    requestId,
                    null,
                    "Lỗi hệ thống khi xe ra: "
                    +
                    ex.GetBaseException().Message
                );
            }
            finally
            {
                _operationLock.Release();
            }
        }


        // =====================================================
        // CREATE PARKING SERVICE
        // =====================================================

        private static ParkingService CreateParkingService(
            SmartParkingDbContext db)
        {
            EfVehicleRepository vehicleRepository =
                new EfVehicleRepository(
                    db
                );


            EfParkingSlotRepository slotRepository =
                new EfParkingSlotRepository(
                    db
                );


            EfParkingSessionRepository sessionRepository =
                new EfParkingSessionRepository(
                    db
                );


            PricingService pricingService =
                new PricingService();


            ParkingService parkingService =
                new ParkingService(
                    vehicleRepository,
                    slotRepository,
                    sessionRepository,
                    pricingService
                );


            return parkingService;
        }


        // =====================================================
        // ENTRY FAILURE RESULT
        // =====================================================

        private static async Task PublishEntryFailureAsync(
            MqttService mqtt,
            string? requestId,
            string? licensePlate,
            string message)
        {
            EntryResult result =
                new EntryResult
                {
                    RequestId =
                        requestId,

                    Success =
                        false,

                    LicensePlate =
                        licensePlate,

                    Message =
                        message
                };


            string json =
                JsonSerializer.Serialize(
                    result,
                    JsonOptions
                );


            await mqtt.PublishAsync(
                MqttService.EntryResultTopic,
                json
            );
        }


        // =====================================================
        // EXIT FAILURE RESULT
        // =====================================================

        private static async Task PublishExitFailureAsync(
            MqttService mqtt,
            string? requestId,
            string? licensePlate,
            string message)
        {
            ExitResult result =
                new ExitResult
                {
                    RequestId =
                        requestId,

                    Success =
                        false,

                    LicensePlate =
                        licensePlate,

                    Message =
                        message
                };


            string json =
                JsonSerializer.Serialize(
                    result,
                    JsonOptions
                );


            await mqtt.PublishAsync(
                MqttService.ExitResultTopic,
                json
            );
        }


        // =====================================================
        // REQUEST ID FROM RAW PAYLOAD
        // =====================================================

        private static string? TryGetRequestIdFromPayload(
            string payload)
        {
            if (string.IsNullOrWhiteSpace(
                    payload
                ))
            {
                return null;
            }


            try
            {
                using JsonDocument document =
                    JsonDocument.Parse(
                        payload
                    );


                if (!document.RootElement.TryGetProperty(
                        "requestId",
                        out JsonElement requestIdElement
                    ))
                {
                    return null;
                }


                if (requestIdElement.ValueKind !=
                    JsonValueKind.String)
                {
                    return null;
                }


                return NormalizeRequestId(
                    requestIdElement.GetString()
                );
            }
            catch
            {
                return null;
            }
        }


        // =====================================================
        // NORMALIZE REQUEST ID
        // =====================================================

        private static string? NormalizeRequestId(
            string? value)
        {
            if (string.IsNullOrWhiteSpace(
                    value
                ))
            {
                return null;
            }


            string requestId =
                value.Trim();


            // Guid.ToString("N") = 32 ký tự.
            // Ta vẫn cho phép ID khác nếu sau này cần mở rộng,
            // nhưng giới hạn độ dài để tránh dữ liệu bất thường.

            if (requestId.Length >
                100)
            {
                return null;
            }


            return requestId;
        }


        // =====================================================
        // NORMALIZE LICENSE PLATE
        // =====================================================

        private static string NormalizeLicensePlate(
            string value)
        {
            return value
                .Trim()
                .Replace(
                    " ",
                    string.Empty
                )
                .ToUpperInvariant();
        }


        // =====================================================
        // PARSE VEHICLE TYPE
        // =====================================================

        private static bool TryParseVehicleType(
            string? value,
            out VehicleType vehicleType)
        {
            vehicleType =
                VehicleType.Motorcycle;


            if (string.IsNullOrWhiteSpace(
                    value
                ))
            {
                return false;
            }


            if (value.Equals(
                    "Motorcycle",
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                vehicleType =
                    VehicleType.Motorcycle;

                return true;
            }


            if (value.Equals(
                    "Car",
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                vehicleType =
                    VehicleType.Car;

                return true;
            }


            return false;
        }


        // =====================================================
        // ENTRY REQUEST MODEL
        // =====================================================

        private sealed class EntryRequest
        {
            public string? RequestId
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
        }


        // =====================================================
        // EXIT REQUEST MODEL
        // =====================================================

        private sealed class ExitRequest
        {
            public string? RequestId
            {
                get;
                set;
            }


            public string? LicensePlate
            {
                get;
                set;
            }
        }


        // =====================================================
        // ENTRY RESULT MODEL
        // =====================================================

        private sealed class EntryResult
        {
            public string? RequestId
            {
                get;
                set;
            }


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


            public string Message
            {
                get;
                set;
            } =
                string.Empty;
        }


        // =====================================================
        // EXIT RESULT MODEL
        // =====================================================

        private sealed class ExitResult
        {
            public string? RequestId
            {
                get;
                set;
            }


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
            } =
                string.Empty;
        }
    }
}
using SmartParking.Application.Interfaces;
using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

namespace SmartParking.Application.Services
{
    public class ParkingService
    {
        // ======================================
        // REPOSITORIES
        // ======================================

        private readonly IVehicleRepository _vehicleRepository;
        private readonly IParkingSlotRepository _slotRepository;
        private readonly IParkingSessionRepository _sessionRepository;

        private readonly PricingService _pricingService;


        // ======================================
        // CONSTRUCTOR
        // ======================================

        public ParkingService(
            IVehicleRepository vehicleRepository,
            IParkingSlotRepository slotRepository,
            IParkingSessionRepository sessionRepository,
            PricingService pricingService)
        {
            _vehicleRepository = vehicleRepository;
            _slotRepository = slotRepository;
            _sessionRepository = sessionRepository;
            _pricingService = pricingService;
        }


        // ======================================
        // CHECK-IN CÁCH 1
        // NGƯỜI DÙNG CHỌN SLOT CỤ THỂ
        // ======================================

        public ParkingSession CheckIn(
            int vehicleId,
            int slotId)
        {
            // 1. Tìm Vehicle
            var vehicle =
                _vehicleRepository.GetById(vehicleId);

            if (vehicle == null)
            {
                throw new Exception(
                    $"Không tìm thấy Vehicle ID = {vehicleId}"
                );
            }


            // 2. Tìm ParkingSlot
            var slot =
                _slotRepository.GetById(slotId);

            if (slot == null)
            {
                throw new Exception(
                    $"Không tìm thấy ParkingSlot ID = {slotId}"
                );
            }


            // 3. Kiểm tra Vehicle đã có Active Session chưa
            var activeSession =
                _sessionRepository
                    .GetActiveSessionByVehicleId(vehicleId);

            if (activeSession != null)
            {
                throw new Exception(
                    "Xe đang có một lượt gửi đang hoạt động"
                );
            }


            // 4. Kiểm tra Slot có Available không
            if (slot.Status != ParkingSlotStatus.Available)
            {
                throw new Exception(
                    "Chỗ đỗ không khả dụng"
                );
            }
            if (slot.VehicleType != vehicle.VehicleType)
        {
    throw new Exception(
        "Chỗ đỗ không phù hợp với loại xe"
    );
}


            // 5. Tạo ParkingSession
            var session = new ParkingSession
            {
                VehicleID = vehicle.ID,
                ParkingSlot = slot.ID,
                EntryTime = DateTime.Now,
                ExitTime = null,
                Fee = 0,
                Status = ParkingSessionStatus.Active
            };


            // 6. Chuyển trạng thái Slot
            slot.Status =
                ParkingSlotStatus.Occupied;


            // 7. Lưu Session xuống database
            _sessionRepository.Add(session);


            // 8. Lưu trạng thái Slot xuống database
            _slotRepository.Update(slot);


            // 9. Trả Session
            return session;
        }


        // ======================================
        // CHECK-IN CÁCH 2
        // HỆ THỐNG TỰ TÌM SLOT TRỐNG
        // ======================================

        public ParkingSession CheckIn(
            int vehicleId)
        {
            // 1. Tìm Vehicle
            var vehicle =
                _vehicleRepository.GetById(vehicleId);

            if (vehicle == null)
            {
                throw new Exception(
                    $"Không tìm thấy Vehicle ID = {vehicleId}"
                );
            }


            // 2. Kiểm tra Vehicle đã có Active Session chưa
            var activeSession =
                _sessionRepository
                    .GetActiveSessionByVehicleId(vehicleId);

            if (activeSession != null)
            {
                throw new Exception(
                    "Xe đang có một lượt gửi đang hoạt động"
                );
            }


            // 3. Tự tìm Slot đang Available
            var slot =
    _slotRepository.GetAvailableSlot(
        vehicle.VehicleType
    );

            if (slot == null)
            {
                throw new Exception(
                    "Bãi đỗ hiện không còn chỗ trống"
                );
            }


            // 4. Tạo ParkingSession
            var session = new ParkingSession
            {
                VehicleID = vehicle.ID,
                ParkingSlot = slot.ID,
                EntryTime = DateTime.Now,
                ExitTime = null,
                Fee = 0,
                Status = ParkingSessionStatus.Active
            };


            // 5. Chuyển Slot sang Occupied
            slot.Status =
                ParkingSlotStatus.Occupied;


            // 6. Lưu Session
            _sessionRepository.Add(session);


            // 7. Lưu trạng thái Slot
            _slotRepository.Update(slot);


            // 8. Trả Session
            return session;
        }


        // ======================================
        // CHECK-OUT
        // ======================================

        public ParkingSession CheckOut(
            int vehicleId)
        {
            // 1. Tìm Vehicle
            var vehicle =
                _vehicleRepository.GetById(vehicleId);

            if (vehicle == null)
            {
                throw new Exception(
                    $"Không tìm thấy Vehicle ID = {vehicleId}"
                );
            }


            // 2. Tìm Active Session của xe
            var session =
                _sessionRepository
                    .GetActiveSessionByVehicleId(vehicleId);

            if (session == null)
            {
                throw new Exception(
                    "Xe không có lượt gửi đang hoạt động"
                );
            }


            // 3. Tìm ParkingSlot mà xe đang sử dụng
            var slot =
                _slotRepository.GetById(
                    session.ParkingSlot
                );

            if (slot == null)
            {
                throw new Exception(
                    "Không tìm thấy chỗ đỗ của lượt gửi"
                );
            }


            // 4. Tính phí
           DateTime exitTime =
    DateTime.Now;

decimal money =
    _pricingService.Fee(
        vehicle.VehicleType,
        session.EntryTime,
        exitTime
    );


            // 5. Cập nhật ParkingSession
            session.ExitTime =
                DateTime.Now;

            session.Fee =
                money;

            session.Status =
                ParkingSessionStatus.Completed;


            // 6. Trả Slot về Available
            slot.Status =
                ParkingSlotStatus.Available;


            // 7. Update Session xuống database
            _sessionRepository.Update(
                session
            );


            // 8. Update Slot xuống database
            _slotRepository.Update(
                slot
            );


            // 9. Trả Session sau khi Checkout
            return session;
        }
    }
}
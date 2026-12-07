﻿using SmartParking.Application.Interfaces;
using SmartParking.Application.Services;

using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

using SmartParking.Infrastructure.Data;
using SmartParking.Infrastructure.Repositories;


// ======================================
// SMART PARKING - ENTITY FRAMEWORK CORE
// ======================================

Console.WriteLine("======================================");
Console.WriteLine("        SMART PARKING - EF CORE");
Console.WriteLine("======================================");


// ======================================
// DATABASE
// ======================================

using var db = new SmartParkingDbContext();


// ======================================
// REPOSITORIES
// ======================================

IVehicleRepository vehicleRepository =
    new EfVehicleRepository(db);

IParkingSlotRepository slotRepository =
    new EfParkingSlotRepository(db);

IParkingSessionRepository sessionRepository =
    new EfParkingSessionRepository(db);


// ======================================
// SERVICES
// ======================================

var pricingService =
    new PricingService();

var parkingService =
    new ParkingService(
        vehicleRepository,
        slotRepository,
        sessionRepository,
        pricingService
    );


// ======================================
// TẠO VEHICLE NẾU CHƯA CÓ
// ======================================

var vehicle =
    vehicleRepository.GetById(1);

if (vehicle == null)
{
    vehicle = new Vehicle
    {
        ID = 1,
        LicensePlate = "29A1-12345",
        VehicleType = VehicleType.Motorcycle
    };

    vehicleRepository.Add(vehicle);

    Console.WriteLine("Đã tạo Vehicle.");
}
else
{
    Console.WriteLine("Vehicle đã tồn tại.");
}


// ======================================
// TẠO PARKING SLOT NẾU CHƯA CÓ
// ======================================

var slot =
    slotRepository.GetById(1);

if (slot == null)
{
    slot = new ParkingSlot
    {
        ID = 1,
        SlotNumber = "A01",
        Status = ParkingSlotStatus.Available
    };

    slotRepository.Add(slot);

    Console.WriteLine("Đã tạo ParkingSlot.");
}
else
{
    Console.WriteLine("ParkingSlot đã tồn tại.");
}


// ======================================
// KIỂM TRA ACTIVE SESSION
// ======================================

var activeSession =
    sessionRepository
        .GetActiveSessionByVehicleId(
            vehicle.ID
        );


// ======================================
// CHECK-IN
// ======================================

if (activeSession == null)
{
    Console.WriteLine();
    Console.WriteLine("===== TRƯỚC CHECK-IN =====");

    Console.WriteLine(
        $"Biển số: {vehicle.LicensePlate}"
    );

    Console.WriteLine(
        $"Loại xe: {vehicle.VehicleType}"
    );

    Console.WriteLine(
        $"Chỗ đỗ: {slot.SlotNumber}"
    );

    Console.WriteLine(
        $"Trạng thái slot: {slot.Status}"
    );


    activeSession =
        parkingService.CheckIn(
            vehicle.ID,
            slot.ID
        );


    Console.WriteLine();
    Console.WriteLine("===== SAU CHECK-IN =====");

    Console.WriteLine(
        $"Session ID: {activeSession.ID}"
    );

    Console.WriteLine(
        $"Thời gian vào: {activeSession.EntryTime}"
    );

    Console.WriteLine(
        $"Trạng thái session: {activeSession.Status}"
    );

    Console.WriteLine(
        $"Trạng thái slot: {slot.Status}"
    );
}
else
{
    Console.WriteLine();
    Console.WriteLine(
        $"Xe đang có Active Session ID = {activeSession.ID}"
    );
}


// ======================================
// CHECK-OUT
// ======================================

Console.WriteLine();
Console.WriteLine("===== CHECK-OUT =====");

activeSession =
    parkingService.CheckOut(
        vehicle.ID
    );


// ======================================
// KẾT QUẢ CHECK-OUT
// ======================================

Console.WriteLine(
    $"Session ID: {activeSession.ID}"
);

Console.WriteLine(
    $"Thời gian vào: {activeSession.EntryTime}"
);

Console.WriteLine(
    $"Thời gian ra: {activeSession.ExitTime}"
);

Console.WriteLine(
    $"Tiền gửi xe: {activeSession.Fee:N0} VNĐ"
);

Console.WriteLine(
    $"Trạng thái session: {activeSession.Status}"
);

Console.WriteLine(
    $"Trạng thái slot: {slot.Status}"
);


// ======================================
// DANH SÁCH VEHICLE
// ======================================

Console.WriteLine();
Console.WriteLine("===== DANH SÁCH XE =====");

foreach (var v in vehicleRepository.GetAll())
{
    Console.WriteLine(
        $"ID: {v.ID} | " +
        $"Biển số: {v.LicensePlate} | " +
        $"Loại: {v.VehicleType}"
    );
}


// ======================================
// DANH SÁCH PARKING SLOT
// ======================================

Console.WriteLine();
Console.WriteLine("===== DANH SÁCH CHỖ ĐỖ =====");

foreach (var s in slotRepository.GetAll())
{
    Console.WriteLine(
        $"ID: {s.ID} | " +
        $"Slot: {s.SlotNumber} | " +
        $"Status: {s.Status}"
    );
}


// ======================================
// LỊCH SỬ PARKING SESSION
// ======================================

Console.WriteLine();
Console.WriteLine("===== LỊCH SỬ GỬI XE =====");

foreach (var s in sessionRepository.GetAll())
{
    Console.WriteLine(
        $"ID: {s.ID} | " +
        $"VehicleID: {s.VehicleID} | " +
        $"SlotID: {s.ParkingSlot} | " +
        $"Vào: {s.EntryTime} | " +
        $"Ra: {s.ExitTime} | " +
        $"Status: {s.Status} | " +
        $"Fee: {s.Fee:N0}"
    );
}
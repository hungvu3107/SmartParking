using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

namespace SmartParking.Infrastructure.Data
{
    public static class ParkingDataSeeder
    {
        // =====================================================
        // OPERATIONAL SLOT NUMBERS
        // =====================================================

        private static readonly string[] OperationalSlotNumbers =
        {
            "A01",
            "A02",
            "A03",
            "A04",

            "B01",
            "B02",
            "B03",
            "B04"
        };


        // =====================================================
        // PASSWORD CONFIG
        // =====================================================

        private const int PasswordSaltSize =
            16;

        private const int PasswordHashSize =
            32;

        private const int PasswordIterations =
            100000;


        // =====================================================
        // MAIN ENTRY
        // =====================================================

        public static void EnsureParkingLayout(
            SmartParkingDbContext db)
        {
            // =================================================
            // 1. ENSURE DEFAULT ADMIN
            // =================================================

            EnsureDefaultAdmin(
                db
            );


            // =================================================
            // 2. ENSURE AREAS
            // =================================================

            ParkingArea areaA =
                EnsureArea(
                    db,
                    "Khu A",
                    "Khu vực dành cho xe máy"
                );


            ParkingArea areaB =
                EnsureArea(
                    db,
                    "Khu B",
                    "Khu vực dành cho ô tô"
                );


            db.SaveChanges();


            // =================================================
            // 3. ENSURE MOTORCYCLE SLOTS
            // =================================================

            EnsureSlot(
                db,
                "A01",
                areaA.ID,
                VehicleType.Motorcycle
            );


            EnsureSlot(
                db,
                "A02",
                areaA.ID,
                VehicleType.Motorcycle
            );


            EnsureSlot(
                db,
                "A03",
                areaA.ID,
                VehicleType.Motorcycle
            );


            EnsureSlot(
                db,
                "A04",
                areaA.ID,
                VehicleType.Motorcycle
            );


            // =================================================
            // 4. ENSURE CAR SLOTS
            // =================================================

            EnsureSlot(
                db,
                "B01",
                areaB.ID,
                VehicleType.Car
            );


            EnsureSlot(
                db,
                "B02",
                areaB.ID,
                VehicleType.Car
            );


            EnsureSlot(
                db,
                "B03",
                areaB.ID,
                VehicleType.Car
            );


            EnsureSlot(
                db,
                "B04",
                areaB.ID,
                VehicleType.Car
            );


            db.SaveChanges();


            // =================================================
            // 5. REPAIR ACTIVE SESSIONS
            // =================================================

            RepairActiveSessions(
                db
            );


            // =================================================
            // 6. SYNC SLOT STATUS
            // =================================================

            SyncParkingSlotStatuses(
                db
            );


            // =================================================
            // 7. CLEAN OLD TEST SLOTS
            // =================================================

            CleanupLegacyTestSlots(
                db
            );


            db.SaveChanges();
        }


        // =====================================================
        // ENSURE DEFAULT ADMIN
        // =====================================================

        private static void EnsureDefaultAdmin(
            SmartParkingDbContext db)
        {
            List<User> users =
                db.Users
                    .ToList();


            User? admin =
                users.FirstOrDefault(
                    user =>
                        string.Equals(
                            user.Username,
                            "admin",
                            StringComparison.OrdinalIgnoreCase
                        )
                );


            // =================================================
            // CREATE ADMIN
            // =================================================

            if (admin == null)
            {
                admin =
                    new User
                    {
                        Username =
                            "admin",

                        PasswordHash =
                            HashPassword(
                                "123456"
                            ),

                        FullName =
                            "Administrator",

                        Role =
                            UserRole.Admin,

                        IsActive =
                            true
                    };


                db.Users.Add(
                    admin
                );


                db.SaveChanges();


                return;
            }


            // =================================================
            // REPAIR EXISTING ADMIN
            // =================================================

            bool changed =
                false;


            if (string.IsNullOrWhiteSpace(
                    admin.FullName
                ))
            {
                admin.FullName =
                    "Administrator";


                changed =
                    true;
            }


            if (admin.Role !=
                UserRole.Admin)
            {
                admin.Role =
                    UserRole.Admin;


                changed =
                    true;
            }


            if (!admin.IsActive)
            {
                admin.IsActive =
                    true;


                changed =
                    true;
            }


            // Chỉ tạo password mặc định nếu dữ liệu password
            // đang bị thiếu.
            //
            // Không reset password của admin đã tồn tại.

            if (string.IsNullOrWhiteSpace(
                    admin.PasswordHash
                ))
            {
                admin.PasswordHash =
                    HashPassword(
                        "123456"
                    );


                changed =
                    true;
            }


            if (changed)
            {
                db.SaveChanges();
            }
        }


        // =====================================================
        // PASSWORD HASH
        // =====================================================

        private static string HashPassword(
            string password)
        {
            byte[] salt =
                RandomNumberGenerator.GetBytes(
                    PasswordSaltSize
                );


            byte[] hash =
                Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    PasswordIterations,
                    HashAlgorithmName.SHA256,
                    PasswordHashSize
                );


            string saltBase64 =
                Convert.ToBase64String(
                    salt
                );


            string hashBase64 =
                Convert.ToBase64String(
                    hash
                );


            return
                $"{saltBase64}:{hashBase64}";
        }


        // =====================================================
        // ENSURE AREA
        // =====================================================

        private static ParkingArea EnsureArea(
            SmartParkingDbContext db,
            string areaName,
            string description)
        {
            var areas =
                db.ParkingAreas
                    .ToList();


            var area =
                areas.FirstOrDefault(
                    item =>
                        string.Equals(
                            item.AreaName,
                            areaName,
                            StringComparison.OrdinalIgnoreCase
                        )
                );


            // =================================================
            // CREATE
            // =================================================

            if (area == null)
            {
                area =
                    new ParkingArea
                    {
                        AreaName =
                            areaName,

                        Description =
                            description,

                        IsActive =
                            true
                    };


                db.ParkingAreas.Add(
                    area
                );


                db.SaveChanges();


                return area;
            }


            // =================================================
            // REPAIR EXISTING AREA
            // =================================================

            bool changed =
                false;


            if (area.Description !=
                description)
            {
                area.Description =
                    description;


                changed =
                    true;
            }


            if (!area.IsActive)
            {
                area.IsActive =
                    true;


                changed =
                    true;
            }


            if (changed)
            {
                db.SaveChanges();
            }


            return area;
        }


        // =====================================================
        // ENSURE SLOT
        // =====================================================

        private static void EnsureSlot(
            SmartParkingDbContext db,
            string slotNumber,
            int parkingAreaId,
            VehicleType vehicleType)
        {
            var slots =
                db.ParkingSlots
                    .ToList();


            var slot =
                slots.FirstOrDefault(
                    item =>
                        string.Equals(
                            item.SlotNumber,
                            slotNumber,
                            StringComparison.OrdinalIgnoreCase
                        )
                );


            // =================================================
            // CREATE
            // =================================================

            if (slot == null)
            {
                slot =
                    new ParkingSlot
                    {
                        SlotNumber =
                            slotNumber,

                        ParkingAreaID =
                            parkingAreaId,

                        VehicleType =
                            vehicleType,

                        Status =
                            ParkingSlotStatus.Available
                    };


                db.ParkingSlots.Add(
                    slot
                );


                return;
            }


            // =================================================
            // REPAIR EXISTING SLOT
            // =================================================

            slot.SlotNumber =
                slotNumber;


            slot.ParkingAreaID =
                parkingAreaId;


            slot.VehicleType =
                vehicleType;
        }


        // =====================================================
        // REPAIR ACTIVE SESSIONS
        // =====================================================

        private static void RepairActiveSessions(
            SmartParkingDbContext db)
        {
            var activeSessions =
                db.ParkingSessions
                    .Where(
                        session =>
                            session.ExitTime == null
                    )
                    .OrderBy(
                        session =>
                            session.EntryTime
                    )
                    .ToList();


            if (activeSessions.Count == 0)
            {
                return;
            }


            var vehicles =
                db.Vehicles
                    .ToList();


            var allSlots =
                db.ParkingSlots
                    .ToList();


            var operationalSlots =
                allSlots
                    .Where(
                        slot =>
                            IsOperationalSlot(
                                slot.SlotNumber
                            )
                    )
                    .OrderBy(
                        slot =>
                            slot.SlotNumber
                    )
                    .ToList();


            // =================================================
            // SLOT IDS ALREADY CLAIMED
            // =================================================

            var claimedSlotIds =
                new HashSet<int>();


            // =================================================
            // PASS 1
            //
            // Giữ nguyên những session đang nằm đúng slot.
            // Nếu 2 session cùng trỏ 1 slot thì chỉ session đầu
            // được giữ.
            // =================================================

            foreach (var session
                     in activeSessions)
            {
                var vehicle =
                    vehicles.FirstOrDefault(
                        item =>
                            item.ID ==
                            session.VehicleID
                    );


                if (vehicle == null)
                {
                    continue;
                }


                var currentSlot =
                    operationalSlots.FirstOrDefault(
                        slot =>
                            slot.ID ==
                            session.ParkingSlot
                    );


                if (currentSlot == null)
                {
                    continue;
                }


                bool correctVehicleType =
                    currentSlot.VehicleType ==
                    vehicle.VehicleType;


                bool notClaimed =
                    !claimedSlotIds.Contains(
                        currentSlot.ID
                    );


                if (correctVehicleType &&
                    notClaimed)
                {
                    claimedSlotIds.Add(
                        currentSlot.ID
                    );
                }
            }


            // =================================================
            // PASS 2
            //
            // Di chuyển session lỗi / legacy / trùng slot
            // sang vị trí trống đúng loại.
            // =================================================

            var verifiedSlotIds =
                new HashSet<int>();


            foreach (var session
                     in activeSessions)
            {
                var vehicle =
                    vehicles.FirstOrDefault(
                        item =>
                            item.ID ==
                            session.VehicleID
                    );


                if (vehicle == null)
                {
                    continue;
                }


                var currentSlot =
                    operationalSlots.FirstOrDefault(
                        slot =>
                            slot.ID ==
                            session.ParkingSlot
                    );


                bool currentSlotIsValid =
                    currentSlot != null
                    &&
                    currentSlot.VehicleType ==
                    vehicle.VehicleType
                    &&
                    !verifiedSlotIds.Contains(
                        currentSlot.ID
                    );


                // =================================================
                // CURRENT SLOT OK
                // =================================================

                if (currentSlotIsValid)
                {
                    verifiedSlotIds.Add(
                        currentSlot!.ID
                    );


                    continue;
                }


                // =================================================
                // FIND NEW SLOT
                // =================================================

                var replacementSlot =
                    operationalSlots
                        .Where(
                            slot =>
                                slot.VehicleType ==
                                vehicle.VehicleType
                        )
                        .Where(
                            slot =>
                                !verifiedSlotIds.Contains(
                                    slot.ID
                                )
                        )
                        .FirstOrDefault();


                // =================================================
                // NO FREE SLOT
                //
                // Không tự đóng session.
                // Giữ nguyên dữ liệu để Admin xử lý sau.
                // =================================================

                if (replacementSlot == null)
                {
                    continue;
                }


                session.ParkingSlot =
                    replacementSlot.ID;


                verifiedSlotIds.Add(
                    replacementSlot.ID
                );
            }


            db.SaveChanges();
        }


        // =====================================================
        // SYNC SLOT STATUS
        // =====================================================

        private static void SyncParkingSlotStatuses(
            SmartParkingDbContext db)
        {
            var activeSlotIds =
                db.ParkingSessions
                    .Where(
                        session =>
                            session.ExitTime == null
                    )
                    .Select(
                        session =>
                            session.ParkingSlot
                    )
                    .Distinct()
                    .ToHashSet();


            var slots =
                db.ParkingSlots
                    .ToList();


            foreach (var slot
                     in slots)
            {
                slot.Status =
                    activeSlotIds.Contains(
                        slot.ID
                    )
                        ? ParkingSlotStatus.Occupied
                        : ParkingSlotStatus.Available;
            }


            db.SaveChanges();
        }


        // =====================================================
        // CLEANUP LEGACY TEST SLOTS
        // =====================================================

        private static void CleanupLegacyTestSlots(
            SmartParkingDbContext db)
        {
            string[] legacySlotNumbers =
            {
                "EF-A10",
                "EF-A20"
            };


            var slots =
                db.ParkingSlots
                    .ToList();


            foreach (string legacySlotNumber
                     in legacySlotNumbers)
            {
                var slot =
                    slots.FirstOrDefault(
                        item =>
                            string.Equals(
                                item.SlotNumber,
                                legacySlotNumber,
                                StringComparison.OrdinalIgnoreCase
                            )
                    );


                if (slot == null)
                {
                    continue;
                }


                // =================================================
                // LỊCH SỬ ĐÃ TỪNG DÙNG SLOT NÀY
                // => KHÔNG ĐƯỢC XÓA
                // =================================================

                bool referenced =
                    db.ParkingSessions
                        .Any(
                            session =>
                                session.ParkingSlot ==
                                slot.ID
                        );


                if (referenced)
                {
                    continue;
                }


                db.ParkingSlots.Remove(
                    slot
                );
            }
        }


        // =====================================================
        // OPERATIONAL SLOT
        // =====================================================

        private static bool IsOperationalSlot(
            string slotNumber)
        {
            return OperationalSlotNumbers.Contains(
                slotNumber,
                StringComparer.OrdinalIgnoreCase
            );
        }
    }
}
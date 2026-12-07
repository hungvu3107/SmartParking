using System;
using System.IO;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;

using MySql.Data.MySqlClient;

using SmartParking.Domain.DomainModels;

namespace SmartParking.Infrastructure.Data
{
    public class SmartParkingDbContext : DbContext
    {
        // =====================================================
        // TABLES
        // =====================================================

        public DbSet<ParkingArea> ParkingAreas
        {
            get;
            set;
        }


        public DbSet<ParkingSlot> ParkingSlots
        {
            get;
            set;
        }


        public DbSet<Vehicle> Vehicles
        {
            get;
            set;
        }


        public DbSet<ParkingSession> ParkingSessions
        {
            get;
            set;
        }


        public DbSet<Payment> Payments
        {
            get;
            set;
        }


        public DbSet<User> Users
        {
            get;
            set;
        }


        // =====================================================
        // CONFIGURE DATABASE
        // =====================================================

        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder)
        {
            if (optionsBuilder.IsConfigured)
            {
                return;
            }


            MySqlSettings settings =
                LoadMySqlSettings();


            MySqlConnectionStringBuilder connectionBuilder =
                new MySqlConnectionStringBuilder
                {
                    Server =
                        settings.Host,

                    Port =
                        checked(
                            (uint)settings.Port
                        ),

                    Database =
                        settings.Database,

                    UserID =
                        settings.User,

                    Password =
                        settings.Password,

                    SslMode =
                        MySqlSslMode.Required,

                    ConnectionTimeout =
                        15
                };


            optionsBuilder.UseMySQL(
                connectionBuilder.ConnectionString
            );
        }


        // =====================================================
        // MODEL CONFIGURATION
        // =====================================================

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(
                modelBuilder
            );


            // =================================================
            // PARKING SESSION
            // =================================================

            modelBuilder.Entity<ParkingSession>()
                .Property(
                    session =>
                        session.ParkingSlot
                )
                .HasColumnName(
                    "ParkingSlotID"
                );


            // =================================================
            // PAYMENT TIME
            // =================================================
            //
            // Hóa đơn Pending chưa được thanh toán,
            // vì vậy PaymentTime phải cho phép NULL.
            //
            // =================================================

            modelBuilder.Entity<Payment>()
                .Property(
                    payment =>
                        payment.PaymentTime
                )
                .HasColumnType(
                    "datetime(6)"
                )
                .IsRequired(
                    false
                );


            // =================================================
            // ONE SESSION = ONE PAYMENT
            // =================================================
            //
            // Đây là lớp bảo vệ quan trọng nhất.
            //
            // Dù MQTT gửi request 2 lần hoặc code bị double-click,
            // MySQL cũng không được phép tồn tại 2 Payment cùng
            // ParkingSessionID.
            //
            // =================================================

            modelBuilder.Entity<Payment>()
                .HasIndex(
                    payment =>
                        payment.ParkingSessionID
                )
                .IsUnique()
                .HasDatabaseName(
                    "UX_Payments_ParkingSessionID"
                );
        }


        // =====================================================
        // LOAD APPSETTINGS
        // =====================================================

        private static MySqlSettings LoadMySqlSettings()
        {
            string configPath =
                Path.Combine(
                    AppContext.BaseDirectory,
                    "appsettings.json"
                );


            if (!File.Exists(
                    configPath
                ))
            {
                throw new FileNotFoundException(
                    "Không tìm thấy file appsettings.json.",
                    configPath
                );
            }


            string json =
                File.ReadAllText(
                    configPath
                );


            AppSettings? appSettings =
                JsonSerializer.Deserialize<AppSettings>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive =
                            true
                    }
                );


            if (appSettings?.MySql ==
                null)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy cấu hình MySql trong appsettings.json."
                );
            }


            MySqlSettings settings =
                appSettings.MySql;


            ValidateSettings(
                settings
            );


            return settings;
        }


        // =====================================================
        // VALIDATE
        // =====================================================

        private static void ValidateSettings(
            MySqlSettings settings)
        {
            if (string.IsNullOrWhiteSpace(
                    settings.Host
                ))
            {
                throw new InvalidOperationException(
                    "MySql.Host chưa được cấu hình."
                );
            }


            if (settings.Port <
                    1
                ||
                settings.Port >
                    65535)
            {
                throw new InvalidOperationException(
                    "MySql.Port không hợp lệ."
                );
            }


            if (string.IsNullOrWhiteSpace(
                    settings.Database
                ))
            {
                throw new InvalidOperationException(
                    "MySql.Database chưa được cấu hình."
                );
            }


            if (string.IsNullOrWhiteSpace(
                    settings.User
                ))
            {
                throw new InvalidOperationException(
                    "MySql.User chưa được cấu hình."
                );
            }


            if (string.IsNullOrWhiteSpace(
                    settings.Password
                ))
            {
                throw new InvalidOperationException(
                    "MySql.Password chưa được cấu hình."
                );
            }
        }


        // =====================================================
        // CONFIG MODELS
        // =====================================================

        private sealed class AppSettings
        {
            public MySqlSettings? MySql
            {
                get;
                set;
            }
        }


        private sealed class MySqlSettings
        {
            public string Host
            {
                get;
                set;
            } = string.Empty;


            public int Port
            {
                get;
                set;
            }


            public string Database
            {
                get;
                set;
            } = string.Empty;


            public string User
            {
                get;
                set;
            } = string.Empty;


            public string Password
            {
                get;
                set;
            } = string.Empty;
        }
    }
}
using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;

namespace SmartParking.DesktopApp
{
    internal static class SingleInstanceGuard
    {
        // Giữ Mutex sống trong toàn bộ vòng đời process.
        private static Mutex? _mutex;


        // =====================================================
        // INITIALIZE BEFORE WPF STARTS
        // =====================================================

        [ModuleInitializer]
        internal static void Initialize()
        {
            const string mutexName =
                @"Local\SmartParking.DesktopApp.SingleInstance";


            try
            {
                _mutex =
                    new Mutex(
                        initiallyOwned: true,
                        name: mutexName,
                        createdNew: out bool createdNew
                    );


                // Đây là instance đầu tiên.
                if (createdNew)
                {
                    return;
                }


                // =================================================
                // ĐÃ CÓ DESKTOP APP KHÁC ĐANG CHẠY
                // =================================================

                try
                {
                    _mutex.Dispose();
                }
                catch
                {
                    // Không ảnh hưởng.
                }


                _mutex =
                    null;


                MessageBox.Show(
                    "Smart Parking đang được mở.\n\n" +
                    "Không thể chạy đồng thời hai bản DesktopApp.",
                    "Smart Parking",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );


                // Dừng instance thứ hai trước khi WPF khởi động.
                Environment.Exit(
                    0
                );
            }
            catch (Exception ex)
            {
                // Nếu bản thân cơ chế single-instance gặp lỗi,
                // không làm app chính chết vì tính năng phụ này.

                try
                {
                    MessageBox.Show(
                        "Không thể kiểm tra trạng thái ứng dụng đang chạy.\n\n" +
                        ex.Message,
                        "Smart Parking",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                }
                catch
                {
                    // Không chặn startup.
                }
            }
        }
    }
}
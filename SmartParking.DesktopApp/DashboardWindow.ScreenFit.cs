using System;
using System.Windows;

namespace SmartParking.DesktopApp
{
    public partial class DashboardWindow
    {
        // Chỉ tự căn màn hình đúng 1 lần
        // khi cửa sổ vừa hiển thị.
        private bool _screenFitApplied;


        protected override void OnContentRendered(
            EventArgs e)
        {
            base.OnContentRendered(e);


            if (_screenFitApplied)
            {
                return;
            }


            _screenFitApplied = true;


            FitWindowToScreen();
        }


        private void FitWindowToScreen()
        {
            // ======================================
            // VÙNG MÀN HÌNH CÓ THỂ SỬ DỤNG
            // ======================================
            //
            // WorkArea không bao gồm taskbar.
            //
            // Ví dụ:
            //
            // màn hình 1920x1080
            // taskbar nằm dưới
            //
            // WorkArea chỉ lấy phần còn lại.
            //
            // WPF trả về theo DIP nên hoạt động được
            // cả với scale 100%, 125%, 150%...
            // ======================================

            Rect workArea =
                SystemParameters.WorkArea;


            const double screenMargin =
                12;


            double availableWidth =
                Math.Max(
                    400,
                    workArea.Width -
                    screenMargin * 2
                );


            double availableHeight =
                Math.Max(
                    400,
                    workArea.Height -
                    screenMargin * 2
                );


            // ======================================
            // KÍCH THƯỚC MONG MUỐN
            // ======================================
            //
            // Nếu màn hình đủ lớn:
            // 1360 x 820
            //
            // Nếu màn hình nhỏ hoặc đang scale cao:
            // tự co lại.
            // ======================================

            const double preferredWidth =
                1360;


            const double preferredHeight =
                820;


            double targetWidth =
                Math.Min(
                    preferredWidth,
                    availableWidth
                );


            double targetHeight =
                Math.Min(
                    preferredHeight,
                    availableHeight
                );


            // ======================================
            // MIN SIZE
            // ======================================
            //
            // DashboardWindow.xaml hiện có:
            //
            // MinWidth="1120"
            // MinHeight="700"
            //
            // Nếu màn hình sau scaling nhỏ hơn
            // các giá trị đó thì WPF có thể ép cửa sổ
            // vượt ra ngoài màn hình.
            //
            // Vì vậy ta tự giảm MinWidth / MinHeight
            // theo màn hình hiện tại.
            // ======================================

            if (MinWidth >
                targetWidth)
            {
                MinWidth =
                    targetWidth;
            }


            if (MinHeight >
                targetHeight)
            {
                MinHeight =
                    targetHeight;
            }


            // Không cho user kéo cửa sổ lớn hơn
            // vùng màn hình khả dụng.

            MaxWidth =
                availableWidth;


            MaxHeight =
                availableHeight;


            // ======================================
            // APPLY SIZE
            // ======================================

            Width =
                targetWidth;


            Height =
                targetHeight;


            // ======================================
            // CENTER WINDOW
            // ======================================
            //
            // Không phụ thuộc CenterScreen mặc định.
            // Tự tính lại để không có Left/Top âm.
            // ======================================

            Left =
                workArea.Left +
                (
                    workArea.Width -
                    targetWidth
                ) / 2;


            Top =
                workArea.Top +
                (
                    workArea.Height -
                    targetHeight
                ) / 2;


            // ======================================
            // SAFETY CLAMP
            // ======================================

            double minLeft =
                workArea.Left +
                screenMargin;


            double minTop =
                workArea.Top +
                screenMargin;


            double maxLeft =
                workArea.Right -
                targetWidth -
                screenMargin;


            double maxTop =
                workArea.Bottom -
                targetHeight -
                screenMargin;


            if (Left <
                minLeft)
            {
                Left =
                    minLeft;
            }


            if (Top <
                minTop)
            {
                Top =
                    minTop;
            }


            if (Left >
                maxLeft)
            {
                Left =
                    Math.Max(
                        workArea.Left,
                        maxLeft
                    );
            }


            if (Top >
                maxTop)
            {
                Top =
                    Math.Max(
                        workArea.Top,
                        maxTop
                    );
            }
        }
    }
}
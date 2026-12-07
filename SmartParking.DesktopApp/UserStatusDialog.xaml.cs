using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SmartParking.DesktopApp
{
    public partial class UserStatusDialog : Window
    {
        private readonly bool _isLockAction;


        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public UserStatusDialog(
            string username,
            string fullName,
            bool isCurrentlyActive)
        {
            InitializeComponent();


            _isLockAction =
                isCurrentlyActive;


            string safeUsername =
                string.IsNullOrWhiteSpace(
                    username
                )
                    ? "--"
                    : username;


            string safeFullName =
                string.IsNullOrWhiteSpace(
                    fullName
                )
                    ? safeUsername
                    : fullName;


            // =================================================
            // USER DATA
            // =================================================

            FullNameTextBlock.Text =
                safeFullName;


            UsernameTextBlock.Text =
                $"@{safeUsername}";


            AvatarTextBlock.Text =
                GetAvatarCharacter(
                    safeFullName
                );


            // =================================================
            // MODE
            // =================================================

            if (_isLockAction)
            {
                ConfigureLockMode();
            }
            else
            {
                ConfigureUnlockMode();
            }
        }


        // =====================================================
        // LOCK MODE
        // =====================================================

        private void ConfigureLockMode()
        {
            IconBorder.Background =
                BrushFromHex(
                    "#FEF2F2"
                );


            IconTextBlock.Text =
                "×";


            IconTextBlock.Foreground =
                BrushFromHex(
                    "#DC2626"
                );


            TitleTextBlock.Text =
                "Khóa tài khoản này?";


            DescriptionTextBlock.Text =
                "Tài khoản sẽ tạm thời mất quyền truy cập vào Smart Parking.";


            StatusBadge.Background =
                BrushFromHex(
                    "#ECFDF5"
                );


            StatusTextBlock.Text =
                "Hoạt động";


            StatusTextBlock.Foreground =
                BrushFromHex(
                    "#16A34A"
                );


            NoticeBorder.Background =
                BrushFromHex(
                    "#FFF7ED"
                );


            NoticeBorder.BorderBrush =
                BrushFromHex(
                    "#FED7AA"
                );


            NoticeIconTextBlock.Text =
                "!";


            NoticeIconTextBlock.Foreground =
                BrushFromHex(
                    "#EA580C"
                );


            NoticeTextBlock.Text =
                "Người dùng sẽ không thể đăng nhập cho đến khi quản trị viên mở khóa tài khoản trở lại.";


            NoticeTextBlock.Foreground =
                BrushFromHex(
                    "#9A3412"
                );


            ConfirmButton.Content =
                "Khóa tài khoản";


            ConfirmButton.Style =
                FindResource(
                    "DangerButtonStyle"
                ) as Style;
        }


        // =====================================================
        // UNLOCK MODE
        // =====================================================

        private void ConfigureUnlockMode()
        {
            IconBorder.Background =
                BrushFromHex(
                    "#ECFDF5"
                );


            IconTextBlock.Text =
                "✓";


            IconTextBlock.Foreground =
                BrushFromHex(
                    "#16A34A"
                );


            TitleTextBlock.Text =
                "Mở khóa tài khoản?";


            DescriptionTextBlock.Text =
                "Người dùng sẽ có thể đăng nhập và sử dụng hệ thống trở lại.";


            StatusBadge.Background =
                BrushFromHex(
                    "#FEF2F2"
                );


            StatusTextBlock.Text =
                "Đã khóa";


            StatusTextBlock.Foreground =
                BrushFromHex(
                    "#DC2626"
                );


            NoticeBorder.Background =
                BrushFromHex(
                    "#ECFDF5"
                );


            NoticeBorder.BorderBrush =
                BrushFromHex(
                    "#D1FAE5"
                );


            NoticeIconTextBlock.Text =
                "✓";


            NoticeIconTextBlock.Foreground =
                BrushFromHex(
                    "#16A34A"
                );


            NoticeTextBlock.Text =
                "Sau khi mở khóa, người dùng có thể đăng nhập lại bằng tài khoản và mật khẩu hiện tại.";


            NoticeTextBlock.Foreground =
                BrushFromHex(
                    "#166534"
                );


            ConfirmButton.Content =
                "Mở khóa tài khoản";


            ConfirmButton.Style =
                FindResource(
                    "PrimaryButtonStyle"
                ) as Style;
        }


        // =====================================================
        // AVATAR
        // =====================================================

        private string GetAvatarCharacter(
            string value)
        {
            if (string.IsNullOrWhiteSpace(
                value))
            {
                return "U";
            }


            return value
                .Trim()
                .Substring(
                    0,
                    1
                )
                .ToUpper();
        }


        // =====================================================
        // BRUSH
        // =====================================================

        private SolidColorBrush BrushFromHex(
            string hex)
        {
            return new SolidColorBrush(
                (Color)ColorConverter
                    .ConvertFromString(
                        hex
                    )
            );
        }


        // =====================================================
        // CLOSE
        // =====================================================

        private void CloseButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult =
                false;
        }


        // =====================================================
        // CANCEL
        // =====================================================

        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult =
                false;
        }


        // =====================================================
        // CONFIRM
        // =====================================================

        private void ConfirmButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult =
                true;
        }


        // =====================================================
        // ESC
        // =====================================================

        private void Window_KeyDown(
            object sender,
            KeyEventArgs e)
        {
            if (e.Key ==
                Key.Escape)
            {
                DialogResult =
                    false;
            }
        }
    }
}
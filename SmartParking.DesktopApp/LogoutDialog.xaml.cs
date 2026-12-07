using System.Windows;
using System.Windows.Input;

namespace SmartParking.DesktopApp
{
    public partial class LogoutDialog : Window
    {
        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public LogoutDialog()
        {
            InitializeComponent();
        }


        // =====================================================
        // X BUTTON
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
        // LOGOUT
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
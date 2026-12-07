using System;
using System.Windows;
using System.Windows.Input;

namespace SmartParking.DesktopApp
{
    public partial class PaymentConfirmDialog : Window
    {
        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public PaymentConfirmDialog(
            string licensePlate,
            decimal amount)
        {
            InitializeComponent();


            LicensePlateTextBlock.Text =
                string.IsNullOrWhiteSpace(
                    licensePlate
                )
                    ? "--"
                    : licensePlate;


            AmountTextBlock.Text =
                $"{amount:N0} đ";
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
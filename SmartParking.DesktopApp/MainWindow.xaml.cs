using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

using SmartParking.Application.Services;
using SmartParking.Domain.DomainModels;
using SmartParking.Infrastructure.Data;
using SmartParking.Infrastructure.Repositories;

namespace SmartParking.DesktopApp
{
    public partial class MainWindow : Window
    {
        private bool _isLoggingIn;


        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public MainWindow()
        {
            InitializeComponent();

            Loaded +=
                MainWindow_Loaded;
        }


        // =====================================================
        // LOADED
        // =====================================================

        private void MainWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            UsernameTextBox.Focus();
        }


        // =====================================================
        // LOGIN BUTTON
        // =====================================================

        private void LoginButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Login();
        }


        // =====================================================
        // ENTER PASSWORD
        // =====================================================

        private void PasswordInput_KeyDown(
            object sender,
            KeyEventArgs e)
        {
            if (e.Key ==
                Key.Enter)
            {
                Login();
            }
        }


        // =====================================================
        // LOGIN
        // =====================================================

        private async void Login()
        {
            // Không cho bấm Login nhiều lần trong lúc
            // request tới Aiven đang chạy.
            if (_isLoggingIn)
            {
                return;
            }


            HideLoginMessage();


            string username =
                UsernameTextBox.Text
                    .Trim();


            string password =
                PasswordInput.Password;


            // =================================================
            // VALIDATE USERNAME
            // =================================================

            if (string.IsNullOrWhiteSpace(
                    username
                ))
            {
                ShowLoginMessage(
                    "Vui lòng nhập tên đăng nhập."
                );


                UsernameTextBox.Focus();

                return;
            }


            // =================================================
            // VALIDATE PASSWORD
            // =================================================

            if (string.IsNullOrWhiteSpace(
                    password
                ))
            {
                ShowLoginMessage(
                    "Vui lòng nhập mật khẩu."
                );


                PasswordInput.Focus();

                return;
            }


            _isLoggingIn =
                true;


            // Cho người dùng biết app đang xử lý,
            // đồng thời UI vẫn responsive.
            Mouse.OverrideCursor =
                Cursors.Wait;


            try
            {
                // =================================================
                // AUTHENTICATE OFF UI THREAD
                // =================================================
                //
                // UserService.Login hiện đang dùng repository
                // đồng bộ và PBKDF2 100000 vòng.
                //
                // Nếu chạy trực tiếp trên UI thread thì cửa sổ
                // đăng nhập sẽ bị đứng trong lúc:
                //
                // - truy vấn Aiven MySQL qua Internet
                // - verify password
                //
                // Vì vậy cho toàn bộ phần này chạy ở thread khác.
                // =================================================

                User? user =
                    await Task.Run(
                        () =>
                        {
                            using SmartParkingDbContext db =
                                new SmartParkingDbContext();


                            EfUserRepository userRepository =
                                new EfUserRepository(
                                    db
                                );


                            UserService userService =
                                new UserService(
                                    userRepository
                                );


                            return userService.Login(
                                username,
                                password
                            );
                        }
                    );


                // =================================================
                // WRONG USERNAME / PASSWORD
                // =================================================

                if (user ==
                    null)
                {
                    ShowLoginMessage(
                        "Tên đăng nhập hoặc mật khẩu không đúng."
                    );


                    PasswordInput.Password =
                        string.Empty;


                    PasswordInput.Focus();

                    return;
                }


                // =================================================
                // ACCOUNT STATUS
                // =================================================

                if (!user.IsActive)
                {
                    ShowLoginMessage(
                        "Tài khoản này đang bị khóa. " +
                        "Vui lòng liên hệ quản trị viên."
                    );


                    PasswordInput.Password =
                        string.Empty;


                    PasswordInput.Focus();

                    return;
                }


                // =================================================
                // OPEN DASHBOARD
                // =================================================

                DashboardWindow dashboard =
                    new DashboardWindow(
                        user
                    );


                dashboard.Show();


                Close();
            }
            catch (Exception ex)
            {
                ShowLoginMessage(
                    $"Không thể đăng nhập: {ex.Message}"
                );
            }
            finally
            {
                _isLoggingIn =
                    false;


                Mouse.OverrideCursor =
                    null;
            }
        }


        // =====================================================
        // SHOW LOGIN MESSAGE
        // =====================================================

        private void ShowLoginMessage(
            string message)
        {
            LoginMessageTextBlock.Text =
                message;


            LoginMessageBorder.Visibility =
                Visibility.Visible;
        }


        // =====================================================
        // HIDE LOGIN MESSAGE
        // =====================================================

        private void HideLoginMessage()
        {
            LoginMessageTextBlock.Text =
                string.Empty;


            LoginMessageBorder.Visibility =
                Visibility.Collapsed;
        }


        // =====================================================
        // CLOSE
        // =====================================================

        protected override void OnClosed(
            EventArgs e)
        {
            Loaded -=
                MainWindow_Loaded;


            base.OnClosed(
                e
            );
        }
    }
}
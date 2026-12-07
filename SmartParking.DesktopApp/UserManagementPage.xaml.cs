using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using Microsoft.EntityFrameworkCore;

using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;
using SmartParking.Infrastructure.Data;

namespace SmartParking.DesktopApp
{
    public partial class UserManagementPage : UserControl, IDisposable
    {
        private const int PasswordIterations =
            100000;


        private const int SaltSize =
            16;


        private const int HashSize =
            32;


        private readonly SmartParkingDbContext _db;


        private bool _isDisposed;

        private bool _isRefreshing;


        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public UserManagementPage()
        {
            InitializeComponent();


            _db =
                new SmartParkingDbContext();


            Loaded +=
                UserManagementPage_Loaded;


            IsVisibleChanged +=
                UserManagementPage_IsVisibleChanged;
        }


        // =====================================================
        // EVENTS
        // =====================================================

        private async void UserManagementPage_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            if (IsVisible &&
                !_isDisposed)
            {
                await RefreshUsersAsync();
            }
        }


        private async void UserManagementPage_IsVisibleChanged(
            object sender,
            DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible &&
                IsLoaded &&
                !_isDisposed)
            {
                await RefreshUsersAsync();
            }
        }


        // =====================================================
        // CREATE USER
        // =====================================================

        private async void CreateUserButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            SetCreateMessage(
                string.Empty,
                true
            );


            try
            {
                string fullName =
                    FullNameTextBox.Text
                        .Trim();


                string username =
                    UsernameTextBox.Text
                        .Trim();


                string password =
                    PasswordInput.Password;


                if (string.IsNullOrWhiteSpace(
                        fullName
                    ))
                {
                    SetCreateMessage(
                        "Vui lòng nhập họ và tên.",
                        false
                    );

                    return;
                }


                if (string.IsNullOrWhiteSpace(
                        username
                    ))
                {
                    SetCreateMessage(
                        "Vui lòng nhập tên đăng nhập.",
                        false
                    );

                    return;
                }


                if (username.Length <
                    3)
                {
                    SetCreateMessage(
                        "Tên đăng nhập phải có ít nhất 3 ký tự.",
                        false
                    );

                    return;
                }


                if (username.Any(
                        char.IsWhiteSpace
                    ))
                {
                    SetCreateMessage(
                        "Tên đăng nhập không được chứa khoảng trắng.",
                        false
                    );

                    return;
                }


                if (password.Length <
                    6)
                {
                    SetCreateMessage(
                        "Mật khẩu phải có ít nhất 6 ký tự.",
                        false
                    );

                    return;
                }


                // =================================================
                // DUPLICATE
                // =================================================

                List<string> usernames =
                    await _db.Users
                        .AsNoTracking()
                        .Select(
                            user =>
                                user.Username
                        )
                        .ToListAsync();


                bool duplicate =
                    usernames.Any(
                        existing =>
                            string.Equals(
                                existing,
                                username,
                                StringComparison.OrdinalIgnoreCase
                            )
                    );


                if (duplicate)
                {
                    SetCreateMessage(
                        "Tên đăng nhập đã tồn tại.",
                        false
                    );

                    return;
                }


                UserRole role =
                    GetSelectedRole();


                // =================================================
                // HASH OFF UI THREAD
                // =================================================

                string passwordHash =
                    await Task.Run(
                        () =>
                            HashPassword(
                                password
                            )
                    );


                User user =
                    new User
                    {
                        FullName =
                            fullName,

                        Username =
                            username,

                        PasswordHash =
                            passwordHash,

                        Role =
                            role,

                        IsActive =
                            true
                    };


                _db.Users.Add(
                    user
                );


                await _db.SaveChangesAsync();


                FullNameTextBox.Clear();


                UsernameTextBox.Clear();


                PasswordInput.Clear();


                RoleComboBox.SelectedIndex =
                    0;


                SetCreateMessage(
                    $"Đã tạo tài khoản {username}.",
                    true
                );


                await RefreshUsersAsync();
            }
            catch (Exception ex)
            {
                SetCreateMessage(
                    "Không thể tạo tài khoản: "
                    +
                    ex.Message,
                    false
                );
            }
        }


        private void SetCreateMessage(
            string message,
            bool success)
        {
            CreateUserMessageTextBlock.Text =
                message;


            CreateUserMessageTextBlock.Foreground =
                success
                    ? BrushFromHex(
                        "#15803D"
                    )
                    : BrushFromHex(
                        "#B91C1C"
                    );
        }


        // =====================================================
        // REFRESH USERS
        // =====================================================

        private async Task RefreshUsersAsync()
        {
            if (_isDisposed ||
                _isRefreshing)
            {
                return;
            }


            _isRefreshing =
                true;


            try
            {
                _db.ChangeTracker.Clear();


                List<User> users =
                    await _db.Users
                        .AsNoTracking()
                        .OrderBy(
                            user =>
                                user.Role
                        )
                        .ThenBy(
                            user =>
                                user.FullName
                        )
                        .ToListAsync();


                TotalUsersTextBlock.Text =
                    users.Count
                        .ToString();


                ActiveUsersTextBlock.Text =
                    users.Count(
                        user =>
                            user.IsActive
                    )
                    .ToString();


                StaffUsersTextBlock.Text =
                    users.Count(
                        user =>
                            user.Role ==
                            UserRole.Staff
                    )
                    .ToString();


                UserCountTextBlock.Text =
                    $"{users.Count} tài khoản";


                UserListPanel.Children.Clear();


                EmptyUsersBorder.Visibility =
                    users.Count ==
                    0
                        ? Visibility.Visible
                        : Visibility.Collapsed;


                int currentUserId =
                    GetCurrentUserId();


                foreach (User user
                         in users)
                {
                    UserListPanel.Children.Add(
                        CreateUserRow(
                            user,
                            currentUserId
                        )
                    );
                }
            }
            catch (Exception ex)
            {
                if (!_isDisposed)
                {
                    MessageBox.Show(
                        "Không thể tải danh sách tài khoản.\n\n"
                        +
                        ex.Message,
                        "Smart Parking",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                }
            }
            finally
            {
                _isRefreshing =
                    false;
            }
        }


        // =====================================================
        // USER ROW
        // =====================================================

        private Border CreateUserRow(
            User user,
            int currentUserId)
        {
            Border row =
                new Border
                {
                    Background =
                        Brushes.White,

                    BorderBrush =
                        BrushFromHex(
                            "#EEF1F5"
                        ),

                    BorderThickness =
                        new Thickness(
                            0,
                            0,
                            0,
                            1
                        ),

                    Padding =
                        new Thickness(
                            20,
                            15,
                            20,
                            15
                        )
                };


            row.MouseEnter +=
                (_, _) =>
                {
                    row.Background =
                        BrushFromHex(
                            "#F8FAFC"
                        );
                };


            row.MouseLeave +=
                (_, _) =>
                {
                    row.Background =
                        Brushes.White;
                };


            Grid grid =
                new Grid();


            double[] widths =
            {
                1.4,
                1.1,
                0.9,
                1,
                0.8
            };


            foreach (double width
                     in widths)
            {
                grid.ColumnDefinitions.Add(
                    new ColumnDefinition
                    {
                        Width =
                            new GridLength(
                                width,
                                GridUnitType.Star
                            )
                    }
                );
            }


            // =================================================
            // FULL NAME
            // =================================================

            StackPanel namePanel =
                new StackPanel();


            TextBlock fullName =
                new TextBlock
                {
                    Text =
                        user.FullName,

                    FontSize =
                        11,

                    FontWeight =
                        FontWeights.SemiBold,

                    Foreground =
                        BrushFromHex(
                            "#111827"
                        )
                };


            namePanel.Children.Add(
                fullName
            );


            if (user.ID ==
                currentUserId)
            {
                TextBlock youText =
                    new TextBlock
                    {
                        Text =
                            "Tài khoản đang đăng nhập",

                        FontSize =
                            8,

                        Foreground =
                            BrushFromHex(
                                "#4F46E5"
                            ),

                        Margin =
                            new Thickness(
                                0,
                                3,
                                0,
                                0
                            )
                    };


                namePanel.Children.Add(
                    youText
                );
            }


            grid.Children.Add(
                namePanel
            );


            // =================================================
            // USERNAME
            // =================================================

            TextBlock username =
                CreateCell(
                    user.Username,
                    "#475467",
                    FontWeights.SemiBold
                );


            Grid.SetColumn(
                username,
                1
            );


            grid.Children.Add(
                username
            );


            // =================================================
            // ROLE
            // =================================================

            Border roleBadge =
                user.Role ==
                UserRole.Admin
                    ? CreateBadge(
                        "Admin",
                        "#EEF2FF",
                        "#4F46E5"
                    )
                    : CreateBadge(
                        "Staff",
                        "#EFF6FF",
                        "#2563EB"
                    );


            Grid.SetColumn(
                roleBadge,
                2
            );


            grid.Children.Add(
                roleBadge
            );


            // =================================================
            // STATUS
            // =================================================

            Border statusBadge =
                user.IsActive
                    ? CreateBadge(
                        "Hoạt động",
                        "#ECFDF3",
                        "#15803D"
                    )
                    : CreateBadge(
                        "Đã khóa",
                        "#FEF2F2",
                        "#B91C1C"
                    );


            Grid.SetColumn(
                statusBadge,
                3
            );


            grid.Children.Add(
                statusBadge
            );


            // =================================================
            // ACTION
            // =================================================

            if (user.ID ==
                currentUserId)
            {
                TextBlock currentText =
                    new TextBlock
                    {
                        Text =
                            "Đang dùng",

                        FontSize =
                            9,

                        Foreground =
                            BrushFromHex(
                                "#98A2B3"
                            ),

                        VerticalAlignment =
                            VerticalAlignment.Center
                    };


                Grid.SetColumn(
                    currentText,
                    4
                );


                grid.Children.Add(
                    currentText
                );
            }
            else
            {
                Button action =
                    new Button
                    {
                        Content =
                            user.IsActive
                                ? "Khóa"
                                : "Mở khóa",

                        Tag =
                            user.ID,

                        Style =
                            FindResource(
                                "UserActionButtonStyle"
                            )
                            as Style,

                        HorizontalAlignment =
                            HorizontalAlignment.Left
                    };


                action.Foreground =
                    user.IsActive
                        ? BrushFromHex(
                            "#B91C1C"
                        )
                        : BrushFromHex(
                            "#15803D"
                        );


                action.Click +=
                    UserStatusButton_Click;


                Grid.SetColumn(
                    action,
                    4
                );


                grid.Children.Add(
                    action
                );
            }


            row.Child =
                grid;


            return row;
        }


        // =====================================================
        // LOCK / UNLOCK
        // =====================================================

        private async void UserStatusButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not int userId)
            {
                return;
            }


            button.IsEnabled =
                false;


            try
            {
                User? user =
                    await _db.Users
                        .FirstOrDefaultAsync(
                            item =>
                                item.ID ==
                                userId
                        );


                if (user ==
                    null)
                {
                    MessageBox.Show(
                        "Không tìm thấy tài khoản.",
                        "Smart Parking",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );

                    return;
                }


                int currentUserId =
                    GetCurrentUserId();


                if (user.ID ==
                    currentUserId)
                {
                    MessageBox.Show(
                        "Bạn không thể khóa tài khoản đang đăng nhập.",
                        "Smart Parking",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );

                    return;
                }


                if (user.IsActive &&
                    user.Role ==
                    UserRole.Admin)
                {
                    int activeAdminCount =
                        await _db.Users.CountAsync(
                            item =>
                                item.Role ==
                                UserRole.Admin
                                &&
                                item.IsActive
                        );


                    if (activeAdminCount <=
                        1)
                    {
                        MessageBox.Show(
                            "Không thể khóa quản trị viên hoạt động cuối cùng.",
                            "Smart Parking",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning
                        );

                        return;
                    }
                }


                UserStatusDialog dialog =
                    new UserStatusDialog(
                        user.Username,
                        user.FullName,
                        user.IsActive
                    );


                Window? owner =
                    Window.GetWindow(
                        this
                    );


                if (owner !=
                    null)
                {
                    dialog.Owner =
                        owner;
                }


                bool? result =
                    dialog.ShowDialog();


                if (result !=
                    true)
                {
                    return;
                }


                user.IsActive =
                    !user.IsActive;


                await _db.SaveChangesAsync();


                await RefreshUsersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể cập nhật trạng thái tài khoản.\n\n"
                    +
                    ex.Message,
                    "Smart Parking",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
            finally
            {
                button.IsEnabled =
                    true;
            }
        }


        // =====================================================
        // CURRENT USER
        // =====================================================

        private int GetCurrentUserId()
        {
            if (Window.GetWindow(
                    this
                )
                is DashboardWindow dashboard)
            {
                return dashboard.CurrentUserId;
            }


            return -1;
        }


        // =====================================================
        // PASSWORD
        // =====================================================

        private static string HashPassword(
            string password)
        {
            byte[] salt =
                RandomNumberGenerator.GetBytes(
                    SaltSize
                );


            byte[] hash =
                Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    PasswordIterations,
                    HashAlgorithmName.SHA256,
                    HashSize
                );


            return
                Convert.ToBase64String(
                    salt
                )
                +
                ":"
                +
                Convert.ToBase64String(
                    hash
                );
        }


        // =====================================================
        // ROLE
        // =====================================================

        private UserRole GetSelectedRole()
        {
            if (RoleComboBox.SelectedItem
                is ComboBoxItem item)
            {
                string tag =
                    item.Tag
                        ?.ToString()
                    ??
                    "Staff";


                if (tag ==
                    "Admin")
                {
                    return
                        UserRole.Admin;
                }
            }


            return
                UserRole.Staff;
        }


        // =====================================================
        // UI HELPERS
        // =====================================================

        private static TextBlock CreateCell(
            string text,
            string foreground,
            FontWeight weight)
        {
            return new TextBlock
            {
                Text =
                    text,

                FontSize =
                    10,

                FontWeight =
                    weight,

                Foreground =
                    BrushFromHex(
                        foreground
                    ),

                VerticalAlignment =
                    VerticalAlignment.Center,

                TextTrimming =
                    TextTrimming.CharacterEllipsis
            };
        }


        private static Border CreateBadge(
            string text,
            string background,
            string foreground)
        {
            Border badge =
                new Border
                {
                    Background =
                        BrushFromHex(
                            background
                        ),

                    CornerRadius =
                        new CornerRadius(
                            10
                        ),

                    Padding =
                        new Thickness(
                            9,
                            5,
                            9,
                            5
                        ),

                    HorizontalAlignment =
                        HorizontalAlignment.Left,

                    VerticalAlignment =
                        VerticalAlignment.Center
                };


            badge.Child =
                new TextBlock
                {
                    Text =
                        text,

                    FontSize =
                        9,

                    FontWeight =
                        FontWeights.SemiBold,

                    Foreground =
                        BrushFromHex(
                            foreground
                        )
                };


            return badge;
        }


        private static SolidColorBrush BrushFromHex(
            string value)
        {
            return new SolidColorBrush(
                (Color)
                ColorConverter.ConvertFromString(
                    value
                )
            );
        }


        // =====================================================
        // DISPOSE
        // =====================================================

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }


            _isDisposed =
                true;


            Loaded -=
                UserManagementPage_Loaded;


            IsVisibleChanged -=
                UserManagementPage_IsVisibleChanged;


            _db.Dispose();
        }
    }
}
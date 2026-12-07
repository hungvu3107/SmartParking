using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

using Microsoft.EntityFrameworkCore;

using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;
using SmartParking.Infrastructure.Data;

namespace SmartParking.DesktopApp
{
    public partial class DashboardWindow : Window
    {
        private readonly User _currentUser;

        private readonly SemaphoreSlim _databaseGate =
            new SemaphoreSlim(
                1,
                1
            );

        private bool _isDisposed;

        private bool _isDashboardLoading;

        private bool _dashboardRefreshPending;

        private bool _dashboardLoaded;


        // =====================================================
        // OPERATIONAL SLOTS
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
        // CHECK-IN STATE
        // =====================================================

        private string? _selectedCheckInArea;

        private VehicleType? _selectedCheckInVehicleType;

        private int _areaAAvailableCount;

        private int _areaBAvailableCount;


        // =====================================================
        // CHECK-OUT STATE
        // =====================================================

        private ParkingSession? _selectedCheckOutSession;

        private DateTime? _selectedCheckOutExitTime;

        private decimal _selectedCheckOutFee;


        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public DashboardWindow(
            User currentUser)
        {
            InitializeComponent();

            _currentUser =
                currentUser;


            // Đảm bảo khi cửa sổ cuối cùng đóng,
            // WPF cũng kết thúc application.
            System.Windows.Application.Current.ShutdownMode =
                ShutdownMode.OnLastWindowClose;


            LoadCurrentUser();

            ConfigurePermissions();

            UpdateCheckInSelectionVisuals();

            PrepareInitialDashboard();


            Loaded +=
                DashboardWindow_Loaded;
        }


        // =====================================================
        // INITIAL LOAD
        // =====================================================

        private async void DashboardWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            Loaded -=
                DashboardWindow_Loaded;


            await LoadDashboardAsync();
        }


        private void PrepareInitialDashboard()
        {
            HideAllPages();


            DashboardPage.Visibility =
                Visibility.Visible;


            SetActiveMenu(
                DashboardMenuButton
            );
        }


        // =====================================================
        // CURRENT USER
        // =====================================================

        private void LoadCurrentUser()
        {
            string displayName =
                string.IsNullOrWhiteSpace(
                    _currentUser.FullName
                )
                    ? _currentUser.Username
                    : _currentUser.FullName;


            CurrentUserNameTextBlock.Text =
                displayName;


            CurrentUserRoleTextBlock.Text =
                _currentUser.Role ==
                UserRole.Admin
                    ? "Admin"
                    : "Staff";


            string avatarText =
                "U";


            if (!string.IsNullOrWhiteSpace(
                    displayName
                ))
            {
                avatarText =
                    displayName
                        .Trim()
                        .Substring(
                            0,
                            1
                        )
                        .ToUpperInvariant();
            }


            UserAvatarTextBlock.Text =
                avatarText;
        }


        // =====================================================
        // PERMISSION
        // =====================================================

        private void ConfigurePermissions()
        {
            bool isAdmin =
                _currentUser.Role ==
                UserRole.Admin;


            RevenueMenuButton.Visibility =
                isAdmin
                    ? Visibility.Visible
                    : Visibility.Collapsed;


            UserManagementMenuButton.Visibility =
                isAdmin
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }


        // =====================================================
        // SIDEBAR SCROLL
        // =====================================================

        private void SidebarScrollViewer_PreviewMouseWheel(
            object sender,
            MouseWheelEventArgs e)
        {
            double newOffset =
                SidebarScrollViewer.VerticalOffset -
                e.Delta;


            SidebarScrollViewer.ScrollToVerticalOffset(
                newOffset
            );


            e.Handled =
                true;
        }


        // =====================================================
        // NAVIGATION
        // =====================================================

        private void HideAllPages()
        {
            if (CheckInMessageTextBlock !=
                null)
            {
                CheckInMessageTextBlock.Text =
                    string.Empty;
            }


            if (CheckOutMessageTextBlock !=
                null)
            {
                CheckOutMessageTextBlock.Text =
                    string.Empty;
            }


            DashboardPage.Visibility =
                Visibility.Collapsed;


            CheckInPage.Visibility =
                Visibility.Collapsed;


            CheckOutPage.Visibility =
                Visibility.Collapsed;


            HistoryPageControl.Visibility =
                Visibility.Collapsed;


            PaymentPageControl.Visibility =
                Visibility.Collapsed;


            RevenueReportPageControl.Visibility =
                Visibility.Collapsed;


            UserManagementPageControl.Visibility =
                Visibility.Collapsed;


            CloseSlotDetail();
        }


        private void ResetMenuStyle()
        {
            Button[] buttons =
            {
                DashboardMenuButton,
                CheckInMenuButton,
                CheckOutMenuButton,
                HistoryMenuButton,
                PaymentMenuButton,
                RevenueMenuButton,
                UserManagementMenuButton
            };


            foreach (Button button
                     in buttons)
            {
                button.Background =
                    Brushes.Transparent;


                button.Foreground =
                    new SolidColorBrush(
                        Color.FromRgb(
                            203,
                            213,
                            225
                        )
                    );


                button.BorderBrush =
                    Brushes.Transparent;


                button.BorderThickness =
                    new Thickness(
                        1
                    );


                button.Effect =
                    null;
            }
        }


        private void SetActiveMenu(
            Button button)
        {
            ResetMenuStyle();


            button.Background =
                new SolidColorBrush(
                    Color.FromRgb(
                        36,
                        49,
                        74
                    )
                );


            button.Foreground =
                Brushes.White;


            button.BorderBrush =
                new SolidColorBrush(
                    Color.FromArgb(
                        105,
                        99,
                        102,
                        241
                    )
                );


            button.BorderThickness =
                new Thickness(
                    1
                );


            button.Effect =
                new DropShadowEffect
                {
                    Color =
                        Color.FromRgb(
                            79,
                            70,
                            229
                        ),

                    BlurRadius =
                        14,

                    ShadowDepth =
                        0,

                    Opacity =
                        0.18
                };
        }


        // =====================================================
        // DASHBOARD MENU
        // =====================================================

        private async void DashboardMenuButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            HideAllPages();


            DashboardPage.Visibility =
                Visibility.Visible;


            SetActiveMenu(
                DashboardMenuButton
            );


            if (!_dashboardLoaded)
            {
                await LoadDashboardAsync();
            }
            else
            {
                _ =
                    LoadDashboardAsync();
            }
        }


        // =====================================================
        // CHECK-IN MENU
        // =====================================================

        private async void CheckInMenuButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            HideAllPages();


            CheckInPage.Visibility =
                Visibility.Visible;


            SetActiveMenu(
                CheckInMenuButton
            );


            if (!_dashboardLoaded)
            {
                await LoadDashboardAsync();
            }


            UpdateCheckInSelectionVisuals();
        }


        // =====================================================
        // CHECK-OUT MENU
        // =====================================================

        private void CheckOutMenuButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            HideAllPages();


            CheckOutPage.Visibility =
                Visibility.Visible;


            SetActiveMenu(
                CheckOutMenuButton
            );
        }


        // =====================================================
        // HISTORY
        // =====================================================

        private void HistoryMenuButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            HideAllPages();


            HistoryPageControl.Visibility =
                Visibility.Visible;


            SetActiveMenu(
                HistoryMenuButton
            );
        }


        // =====================================================
        // PAYMENT
        // =====================================================

        private void PaymentMenuButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            HideAllPages();


            PaymentPageControl.Visibility =
                Visibility.Visible;


            SetActiveMenu(
                PaymentMenuButton
            );
        }


        // =====================================================
        // REVENUE
        // =====================================================

        private void RevenueMenuButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_currentUser.Role !=
                UserRole.Admin)
            {
                return;
            }


            HideAllPages();


            RevenueReportPageControl.Visibility =
                Visibility.Visible;


            SetActiveMenu(
                RevenueMenuButton
            );
        }


        // =====================================================
        // USERS
        // =====================================================

        private void UserManagementMenuButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_currentUser.Role !=
                UserRole.Admin)
            {
                return;
            }


            HideAllPages();


            UserManagementPageControl.Visibility =
                Visibility.Visible;


            SetActiveMenu(
                UserManagementMenuButton
            );
        }


        // =====================================================
        // REFRESH DASHBOARD
        // =====================================================

        private async void RefreshDashboardButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            await LoadDashboardAsync();
        }


        // =====================================================
        // MQTT COMPATIBILITY
        // =====================================================

        private void LoadDashboard()
        {
            _ =
                LoadDashboardAsync();
        }


        // =====================================================
        // LOAD DASHBOARD
        // =====================================================

        private async Task LoadDashboardAsync()
        {
            if (_isDisposed)
            {
                return;
            }


            if (_isDashboardLoading)
            {
                _dashboardRefreshPending =
                    true;

                return;
            }


            _isDashboardLoading =
                true;


            try
            {
                do
                {
                    _dashboardRefreshPending =
                        false;


                    List<ParkingSlot> slots;

                    List<ActiveParkingRow> activeRows;


                    await _databaseGate.WaitAsync();


                    try
                    {
                        using SmartParkingDbContext db =
                            new SmartParkingDbContext();


                        slots =
                            await db.ParkingSlots
                                .AsNoTracking()
                                .Where(
                                    slot =>
                                        OperationalSlotNumbers.Contains(
                                            slot.SlotNumber
                                        )
                                )
                                .OrderBy(
                                    slot =>
                                        slot.SlotNumber
                                )
                                .ToListAsync();


                        List<int> operationalSlotIds =
                            slots
                                .Select(
                                    slot =>
                                        slot.ID
                                )
                                .ToList();


                        activeRows =
                            await (
                                from session
                                    in db.ParkingSessions
                                        .AsNoTracking()

                                join vehicle
                                    in db.Vehicles
                                        .AsNoTracking()

                                    on session.VehicleID
                                    equals vehicle.ID

                                where
                                    session.Status ==
                                    ParkingSessionStatus.Active

                                    &&
                                    operationalSlotIds.Contains(
                                        session.ParkingSlot
                                    )

                                select new ActiveParkingRow
                                {
                                    SessionId =
                                        session.ID,

                                    VehicleId =
                                        vehicle.ID,

                                    ParkingSlotId =
                                        session.ParkingSlot,

                                    EntryTime =
                                        session.EntryTime,

                                    LicensePlate =
                                        vehicle.LicensePlate,

                                    VehicleType =
                                        vehicle.VehicleType
                                }
                            )
                            .ToListAsync();
                    }
                    finally
                    {
                        _databaseGate.Release();
                    }


                    if (_isDisposed)
                    {
                        return;
                    }


                    RenderDashboard(
                        slots,
                        activeRows
                    );


                    _dashboardLoaded =
                        true;

                } while (
                    _dashboardRefreshPending &&
                    !_isDisposed
                );
            }
            catch (Exception ex)
            {
                if (!_isDisposed)
                {
                    MessageBox.Show(
                        "Không thể tải sơ đồ bãi xe.\n\n"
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
                _isDashboardLoading =
                    false;
            }
        }


        // =====================================================
        // RENDER DASHBOARD
        // =====================================================

        private void RenderDashboard(
            List<ParkingSlot> slots,
            List<ActiveParkingRow> activeRows)
        {
            Dictionary<int, ActiveParkingRow> activeBySlot =
                activeRows
                    .GroupBy(
                        row =>
                            row.ParkingSlotId
                    )
                    .ToDictionary(
                        group =>
                            group.Key,

                        group =>
                            group.First()
                    );


            int total =
                slots.Count;


            int occupied =
                slots.Count(
                    slot =>
                        activeBySlot.ContainsKey(
                            slot.ID
                        )
                );


            int available =
                total -
                occupied;


            TotalSlotsTextBlock.Text =
                total.ToString();


            AvailableSlotsTextBlock.Text =
                available.ToString();


            OccupiedSlotsTextBlock.Text =
                occupied.ToString();


            List<ParkingSlot> areaASlots =
                slots
                    .Where(
                        slot =>
                            slot.SlotNumber.StartsWith(
                                "A",
                                StringComparison.OrdinalIgnoreCase
                            )
                    )
                    .ToList();


            List<ParkingSlot> areaBSlots =
                slots
                    .Where(
                        slot =>
                            slot.SlotNumber.StartsWith(
                                "B",
                                StringComparison.OrdinalIgnoreCase
                            )
                    )
                    .ToList();


            int areaAOccupied =
                areaASlots.Count(
                    slot =>
                        activeBySlot.ContainsKey(
                            slot.ID
                        )
                );


            int areaBOccupied =
                areaBSlots.Count(
                    slot =>
                        activeBySlot.ContainsKey(
                            slot.ID
                        )
                );


            _areaAAvailableCount =
                areaASlots.Count -
                areaAOccupied;


            _areaBAvailableCount =
                areaBSlots.Count -
                areaBOccupied;


            AreaAAvailableTextBlock.Text =
                $"{_areaAAvailableCount} trống";


            AreaAOccupiedTextBlock.Text =
                $"{areaAOccupied} đang dùng";


            AreaBAvailableTextBlock.Text =
                $"{_areaBAvailableCount} trống";


            AreaBOccupiedTextBlock.Text =
                $"{areaBOccupied} đang dùng";


            AreaAChoiceAvailabilityTextBlock.Text =
                _areaAAvailableCount >
                0
                    ? $"{_areaAAvailableCount}/{areaASlots.Count} vị trí trống"
                    : "Hết chỗ";


            AreaBChoiceAvailabilityTextBlock.Text =
                _areaBAvailableCount >
                0
                    ? $"{_areaBAvailableCount}/{areaBSlots.Count} vị trí trống"
                    : "Hết chỗ";


            AreaAChoiceAvailabilityTextBlock.Foreground =
                _areaAAvailableCount >
                0
                    ? BrushFromHex(
                        "#15803D"
                    )
                    : BrushFromHex(
                        "#B91C1C"
                    );


            AreaBChoiceAvailabilityTextBlock.Foreground =
                _areaBAvailableCount >
                0
                    ? BrushFromHex(
                        "#15803D"
                    )
                    : BrushFromHex(
                        "#B91C1C"
                    );


            AreaASlotsPanel.Children.Clear();

            AreaBSlotsPanel.Children.Clear();


            foreach (ParkingSlot slot
                     in areaASlots)
            {
                CreateDashboardSlotObjects(
                    slot,
                    activeBySlot,
                    out ParkingSession? session,
                    out Vehicle? vehicle
                );


                AreaASlotsPanel.Children.Add(
                    CreateSlotCard(
                        slot,
                        session,
                        vehicle
                    )
                );
            }


            foreach (ParkingSlot slot
                     in areaBSlots)
            {
                CreateDashboardSlotObjects(
                    slot,
                    activeBySlot,
                    out ParkingSession? session,
                    out Vehicle? vehicle
                );


                AreaBSlotsPanel.Children.Add(
                    CreateSlotCard(
                        slot,
                        session,
                        vehicle
                    )
                );
            }


            UpdateCheckInSelectionVisuals();
        }


        private static void CreateDashboardSlotObjects(
            ParkingSlot slot,
            Dictionary<int, ActiveParkingRow> activeBySlot,
            out ParkingSession? session,
            out Vehicle? vehicle)
        {
            session =
                null;


            vehicle =
                null;


            if (!activeBySlot.TryGetValue(
                    slot.ID,
                    out ActiveParkingRow? row
                ))
            {
                return;
            }


            session =
                new ParkingSession
                {
                    ID =
                        row.SessionId,

                    VehicleID =
                        row.VehicleId,

                    ParkingSlot =
                        row.ParkingSlotId,

                    EntryTime =
                        row.EntryTime,

                    ExitTime =
                        null,

                    Fee =
                        0,

                    Status =
                        ParkingSessionStatus.Active
                };


            vehicle =
                new Vehicle
                {
                    ID =
                        row.VehicleId,

                    LicensePlate =
                        row.LicensePlate,

                    VehicleType =
                        row.VehicleType
                };
        }


        // =====================================================
        // SLOT CARD
        // =====================================================

        private Border CreateSlotCard(
            ParkingSlot slot,
            ParkingSession? activeSession,
            Vehicle? vehicle)
        {
            bool occupied =
                activeSession !=
                null;


            Color backgroundColor =
                occupied
                    ? Color.FromRgb(
                        255,
                        238,
                        238
                    )
                    : Color.FromRgb(
                        235,
                        252,
                        241
                    );


            Color borderColor =
                occupied
                    ? Color.FromRgb(
                        239,
                        68,
                        68
                    )
                    : Color.FromRgb(
                        34,
                        197,
                        94
                    );


            Color accentColor =
                occupied
                    ? Color.FromRgb(
                        185,
                        28,
                        28
                    )
                    : Color.FromRgb(
                        21,
                        128,
                        61
                    );


            Border card =
                new Border
                {
                    Width =
                        190,

                    Height =
                        108,

                    Margin =
                        new Thickness(
                            0,
                            0,
                            12,
                            12
                        ),

                    Padding =
                        new Thickness(
                            14
                        ),

                    CornerRadius =
                        new CornerRadius(
                            12
                        ),

                    Background =
                        new SolidColorBrush(
                            backgroundColor
                        ),

                    BorderBrush =
                        new SolidColorBrush(
                            borderColor
                        ),

                    BorderThickness =
                        new Thickness(
                            1
                        ),

                    Cursor =
                        Cursors.Hand
                };


            Grid root =
                new Grid();


            root.RowDefinitions.Add(
                new RowDefinition
                {
                    Height =
                        GridLength.Auto
                }
            );


            root.RowDefinitions.Add(
                new RowDefinition
                {
                    Height =
                        new GridLength(
                            1,
                            GridUnitType.Star
                        )
                }
            );


            root.RowDefinitions.Add(
                new RowDefinition
                {
                    Height =
                        GridLength.Auto
                }
            );


            Grid header =
                new Grid();


            header.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        new GridLength(
                            1,
                            GridUnitType.Star
                        )
                }
            );


            header.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        GridLength.Auto
                }
            );


            StackPanel titlePanel =
                new StackPanel
                {
                    Orientation =
                        Orientation.Horizontal
                };


            Ellipse statusDot =
                new Ellipse
                {
                    Width =
                        8,

                    Height =
                        8,

                    Fill =
                        new SolidColorBrush(
                            occupied
                                ? Color.FromRgb(
                                    220,
                                    38,
                                    38
                                )
                                : Color.FromRgb(
                                    22,
                                    163,
                                    74
                                )
                        ),

                    Margin =
                        new Thickness(
                            0,
                            0,
                            7,
                            0
                        ),

                    VerticalAlignment =
                        VerticalAlignment.Center
                };


            TextBlock slotText =
                new TextBlock
                {
                    Text =
                        slot.SlotNumber,

                    FontSize =
                        16,

                    FontWeight =
                        FontWeights.SemiBold,

                    Foreground =
                        BrushFromHex(
                            "#111827"
                        ),

                    VerticalAlignment =
                        VerticalAlignment.Center
                };


            titlePanel.Children.Add(
                statusDot
            );


            titlePanel.Children.Add(
                slotText
            );


            header.Children.Add(
                titlePanel
            );


            TextBlock vehicleTypeText =
                new TextBlock
                {
                    Text =
                        slot.VehicleType ==
                        VehicleType.Car
                            ? "Ô tô"
                            : "Xe máy",

                    FontSize =
                        9,

                    Foreground =
                        BrushFromHex(
                            "#667085"
                        ),

                    VerticalAlignment =
                        VerticalAlignment.Center
                };


            Grid.SetColumn(
                vehicleTypeText,
                1
            );


            header.Children.Add(
                vehicleTypeText
            );


            root.Children.Add(
                header
            );


            StackPanel body =
                new StackPanel
                {
                    VerticalAlignment =
                        VerticalAlignment.Center,

                    Margin =
                        new Thickness(
                            0,
                            7,
                            0,
                            5
                        )
                };


            Grid.SetRow(
                body,
                1
            );


            if (occupied &&
                vehicle !=
                null)
            {
                Border plateBorder =
                    new Border
                    {
                        HorizontalAlignment =
                            HorizontalAlignment.Left,

                        Background =
                            Brushes.White,

                        BorderBrush =
                            BrushFromHex(
                                "#CBD5E1"
                            ),

                        BorderThickness =
                            new Thickness(
                                1
                            ),

                        CornerRadius =
                            new CornerRadius(
                                4
                            ),

                        Padding =
                            new Thickness(
                                8,
                                3,
                                8,
                                3
                            )
                    };


                plateBorder.Child =
                    new TextBlock
                    {
                        Text =
                            vehicle.LicensePlate,

                        FontSize =
                            10,

                        FontWeight =
                            FontWeights.SemiBold,

                        Foreground =
                            BrushFromHex(
                                "#111827"
                            )
                    };


                body.Children.Add(
                    plateBorder
                );
            }
            else
            {
                TextBlock availableInfo =
                    new TextBlock
                    {
                        Text =
                            slot.VehicleType ==
                            VehicleType.Car
                                ? "Vị trí dành cho ô tô"
                                : "Vị trí dành cho xe máy",

                        FontSize =
                            9,

                        Foreground =
                            BrushFromHex(
                                "#475467"
                            )
                    };


                body.Children.Add(
                    availableInfo
                );
            }


            root.Children.Add(
                body
            );


            TextBlock statusText =
                new TextBlock
                {
                    Text =
                        occupied
                            ? "Đang sử dụng"
                            : "Sẵn sàng",

                    FontSize =
                        10,

                    FontWeight =
                        FontWeights.SemiBold,

                    Foreground =
                        new SolidColorBrush(
                            accentColor
                        )
                };


            Grid.SetRow(
                statusText,
                2
            );


            root.Children.Add(
                statusText
            );


            card.Child =
                root;


            card.MouseLeftButtonUp +=
                (_, _) =>
                {
                    ShowSlotDetail(
                        slot,
                        activeSession,
                        vehicle
                    );
                };


            return card;
        }


        // =====================================================
        // SLOT DETAILS
        // =====================================================

        private void ShowSlotDetail(
            ParkingSlot slot,
            ParkingSession? activeSession,
            Vehicle? vehicle)
        {
            bool occupied =
                activeSession !=
                null;


            DetailSlotTextBlock.Text =
                slot.SlotNumber;


            DetailAreaTextBlock.Text =
                slot.SlotNumber.StartsWith(
                    "A",
                    StringComparison.OrdinalIgnoreCase
                )
                    ? "Khu A"
                    : "Khu B";


            DetailVehicleTypeTextBlock.Text =
                slot.VehicleType ==
                VehicleType.Car
                    ? "Ô tô"
                    : "Xe máy";


            if (occupied)
            {
                DetailStatusBadge.Background =
                    BrushFromHex(
                        "#FEF2F2"
                    );


                DetailStatusTextBlock.Text =
                    "Đang sử dụng";


                DetailStatusTextBlock.Foreground =
                    BrushFromHex(
                        "#B91C1C"
                    );


                OccupiedVehicleDetailPanel.Visibility =
                    Visibility.Visible;


                AvailableSlotInfoBorder.Visibility =
                    Visibility.Collapsed;


                DetailLicensePlateTextBlock.Text =
                    vehicle?.LicensePlate
                    ??
                    "Không xác định";


                DetailEntryTimeTextBlock.Text =
                    activeSession ==
                    null
                        ? "-"
                        : activeSession.EntryTime.ToString(
                            "dd/MM/yyyy HH:mm"
                        );
            }
            else
            {
                DetailStatusBadge.Background =
                    BrushFromHex(
                        "#ECFDF3"
                    );


                DetailStatusTextBlock.Text =
                    "Sẵn sàng";


                DetailStatusTextBlock.Foreground =
                    BrushFromHex(
                        "#15803D"
                    );


                OccupiedVehicleDetailPanel.Visibility =
                    Visibility.Collapsed;


                AvailableSlotInfoBorder.Visibility =
                    Visibility.Visible;
            }


            SlotDetailOverlay.Visibility =
                Visibility.Visible;
        }


        private void CloseSlotDetail()
        {
            if (SlotDetailOverlay !=
                null)
            {
                SlotDetailOverlay.Visibility =
                    Visibility.Collapsed;
            }
        }


        private void CloseSlotDetailButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            CloseSlotDetail();
        }


        // =====================================================
        // CHECK-IN AREA
        // =====================================================

        private void AreaAOptionButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            SelectCheckInArea(
                "A"
            );
        }


        private void AreaBOptionButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            SelectCheckInArea(
                "B"
            );
        }


        private void SelectCheckInArea(
            string area)
        {
            _selectedCheckInArea =
                area;


            _selectedCheckInVehicleType =
                area ==
                "B"
                    ? VehicleType.Car
                    : VehicleType.Motorcycle;


            CheckInMessageTextBlock.Text =
                string.Empty;


            UpdateCheckInSelectionVisuals();
        }


        private void UpdateCheckInSelectionVisuals()
        {
            if (AreaAOptionButton ==
                    null
                ||
                AreaBOptionButton ==
                    null)
            {
                return;
            }


            bool isAreaA =
                _selectedCheckInArea ==
                "A";


            bool isAreaB =
                _selectedCheckInArea ==
                "B";


            SetChoiceButtonState(
                AreaAOptionButton,
                isAreaA
            );


            AreaASelectedIndicator.Visibility =
                isAreaA
                    ? Visibility.Visible
                    : Visibility.Collapsed;


            SetChoiceButtonState(
                AreaBOptionButton,
                isAreaB
            );


            AreaBSelectedIndicator.Visibility =
                isAreaB
                    ? Visibility.Visible
                    : Visibility.Collapsed;


            if (!isAreaA &&
                !isAreaB)
            {
                SelectedCheckInSummaryTextBlock.Text =
                    "Chưa chọn khu vực";


                SelectedCheckInSummaryTextBlock.Foreground =
                    BrushFromHex(
                        "#667085"
                    );


                CheckInSelectionSummaryBorder.Background =
                    BrushFromHex(
                        "#F8FAFC"
                    );


                CheckInSelectionSummaryBorder.BorderBrush =
                    BrushFromHex(
                        "#E4E7EC"
                    );


                ConfirmCheckInButton.IsEnabled =
                    false;


                return;
            }


            int availableCount =
                isAreaA
                    ? _areaAAvailableCount
                    : _areaBAvailableCount;


            string vehicleName =
                _selectedCheckInVehicleType ==
                VehicleType.Car
                    ? "Ô tô"
                    : "Xe máy";


            if (availableCount >
                0)
            {
                SelectedCheckInSummaryTextBlock.Text =
                    $"Khu {_selectedCheckInArea} · " +
                    $"{vehicleName} · " +
                    $"còn {availableCount} vị trí";


                SelectedCheckInSummaryTextBlock.Foreground =
                    BrushFromHex(
                        "#344054"
                    );


                CheckInSelectionSummaryBorder.Background =
                    BrushFromHex(
                        "#F0FDF4"
                    );


                CheckInSelectionSummaryBorder.BorderBrush =
                    BrushFromHex(
                        "#BBF7D0"
                    );


                ConfirmCheckInButton.IsEnabled =
                    true;
            }
            else
            {
                SelectedCheckInSummaryTextBlock.Text =
                    $"Khu {_selectedCheckInArea} · " +
                    $"{vehicleName} · hết chỗ";


                SelectedCheckInSummaryTextBlock.Foreground =
                    BrushFromHex(
                        "#B91C1C"
                    );


                CheckInSelectionSummaryBorder.Background =
                    BrushFromHex(
                        "#FEF2F2"
                    );


                CheckInSelectionSummaryBorder.BorderBrush =
                    BrushFromHex(
                        "#FECACA"
                    );


                ConfirmCheckInButton.IsEnabled =
                    false;
            }
        }


        private static void SetChoiceButtonState(
            Button button,
            bool selected)
        {
            if (selected)
            {
                button.Background =
                    BrushFromHex(
                        "#F5F3FF"
                    );


                button.BorderBrush =
                    BrushFromHex(
                        "#6366F1"
                    );


                button.BorderThickness =
                    new Thickness(
                        1.5
                    );


                button.Effect =
                    new DropShadowEffect
                    {
                        Color =
                            Color.FromRgb(
                                99,
                                102,
                                241
                            ),

                        BlurRadius =
                            12,

                        ShadowDepth =
                            0,

                        Opacity =
                            0.08
                    };
            }
            else
            {
                button.Background =
                    Brushes.White;


                button.BorderBrush =
                    BrushFromHex(
                        "#E4E7EC"
                    );


                button.BorderThickness =
                    new Thickness(
                        1
                    );


                button.Effect =
                    null;
            }
        }


        // =====================================================
        // LICENSE PLATE
        // =====================================================

        private static string NormalizeLicensePlate(
            string value)
        {
            return value
                .Trim()
                .Replace(
                    " ",
                    string.Empty
                )
                .ToUpperInvariant();
        }


        // =====================================================
        // CHECK-IN
        // =====================================================

        private async void ConfirmCheckInButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            CheckInMessageTextBlock.Text =
                string.Empty;


            if (string.IsNullOrWhiteSpace(
                    _selectedCheckInArea
                )
                ||
                !_selectedCheckInVehicleType.HasValue)
            {
                SetCheckInMessage(
                    "Vui lòng chọn khu vực trước.",
                    false
                );

                return;
            }


            string selectedArea =
                _selectedCheckInArea;


            VehicleType vehicleType =
                _selectedCheckInVehicleType.Value;


            string licensePlate =
                NormalizeLicensePlate(
                    LicensePlateTextBox.Text
                );


            if (string.IsNullOrWhiteSpace(
                    licensePlate
                ))
            {
                SetCheckInMessage(
                    "Vui lòng nhập biển số xe.",
                    false
                );

                return;
            }


            ConfirmCheckInButton.IsEnabled =
                false;


            try
            {
                string? assignedSlotNumber =
                    null;


                await _databaseGate.WaitAsync();


                try
                {
                    using SmartParkingDbContext db =
                        new SmartParkingDbContext();


                    var vehicleInfo =
                        await db.Vehicles
                            .AsNoTracking()
                            .Where(
                                item =>
                                    item.LicensePlate ==
                                    licensePlate
                            )
                            .Select(
                                item =>
                                    new
                                    {
                                        Vehicle =
                                            item,

                                        HasActiveSession =
                                            db.ParkingSessions.Any(
                                                session =>
                                                    session.VehicleID ==
                                                    item.ID
                                                    &&
                                                    session.Status ==
                                                    ParkingSessionStatus.Active
                                            )
                                    }
                            )
                            .FirstOrDefaultAsync();


                    Vehicle? vehicle =
                        vehicleInfo?.Vehicle;


                    if (vehicle !=
                        null)
                    {
                        if (vehicle.VehicleType !=
                            vehicleType)
                        {
                            string existingType =
                                vehicle.VehicleType ==
                                VehicleType.Car
                                    ? "ô tô"
                                    : "xe máy";


                            string selectedType =
                                vehicleType ==
                                VehicleType.Car
                                    ? "ô tô"
                                    : "xe máy";


                            SetCheckInMessage(
                                $"Biển số này đã được ghi nhận là {existingType}, " +
                                $"không thể gửi vào khu dành cho {selectedType}.",
                                false
                            );

                            return;
                        }


                        if (vehicleInfo!.HasActiveSession)
                        {
                            SetCheckInMessage(
                                "Phương tiện này hiện đang ở trong bãi.",
                                false
                            );

                            return;
                        }
                    }


                    ParkingSlot? availableSlot =
                        await db.ParkingSlots
                            .Where(
                                slot =>
                                    OperationalSlotNumbers.Contains(
                                        slot.SlotNumber
                                    )
                                    &&
                                    slot.SlotNumber.StartsWith(
                                        selectedArea
                                    )
                                    &&
                                    slot.VehicleType ==
                                    vehicleType
                                    &&
                                    !db.ParkingSessions.Any(
                                        session =>
                                            session.Status ==
                                            ParkingSessionStatus.Active
                                            &&
                                            session.ParkingSlot ==
                                            slot.ID
                                    )
                            )
                            .OrderBy(
                                slot =>
                                    slot.SlotNumber
                            )
                            .FirstOrDefaultAsync();


                    if (availableSlot ==
                        null)
                    {
                        SetCheckInMessage(
                            $"Khu {selectedArea} hiện không còn vị trí phù hợp.",
                            false
                        );

                        return;
                    }


                    if (vehicle ==
                        null)
                    {
                        vehicle =
                            new Vehicle
                            {
                                LicensePlate =
                                    licensePlate,

                                VehicleType =
                                    vehicleType
                            };


                        db.Vehicles.Add(
                            vehicle
                        );


                        await db.SaveChangesAsync();
                    }


                    ParkingSession session =
                        new ParkingSession
                        {
                            VehicleID =
                                vehicle.ID,

                            ParkingSlot =
                                availableSlot.ID,

                            EntryTime =
                                DateTime.Now,

                            ExitTime =
                                null,

                            Fee =
                                0,

                            Status =
                                ParkingSessionStatus.Active
                        };


                    availableSlot.Status =
                        ParkingSlotStatus.Occupied;


                    db.ParkingSessions.Add(
                        session
                    );


                    await db.SaveChangesAsync();


                    assignedSlotNumber =
                        availableSlot.SlotNumber;
                }
                finally
                {
                    _databaseGate.Release();
                }


                string vehicleTypeName =
                    vehicleType ==
                    VehicleType.Car
                        ? "ô tô"
                        : "xe máy";


                SetCheckInMessage(
                    $"Đã ghi nhận {vehicleTypeName} {licensePlate} " +
                    $"vào vị trí {assignedSlotNumber}.",
                    true
                );


                LicensePlateTextBox.Clear();


                _selectedCheckInArea =
                    null;


                _selectedCheckInVehicleType =
                    null;


                UpdateCheckInSelectionVisuals();


                await LoadDashboardAsync();
            }
            catch (Exception ex)
            {
                SetCheckInMessage(
                    "Không thể ghi nhận xe vào bãi: "
                    +
                    ex.Message,
                    false
                );
            }
            finally
            {
                UpdateCheckInSelectionVisuals();
            }
        }


        private void SetCheckInMessage(
            string message,
            bool success)
        {
            CheckInMessageTextBlock.Text =
                message;


            CheckInMessageTextBlock.Foreground =
                success
                    ? BrushFromHex(
                        "#15803D"
                    )
                    : BrushFromHex(
                        "#B91C1C"
                    );
        }


        // =====================================================
        // CHECK-OUT SEARCH
        // =====================================================

        private async void SearchCheckOutVehicleButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button searchButton)
            {
                return;
            }


            ResetCheckOutSelection();


            string licensePlate =
                NormalizeLicensePlate(
                    CheckOutLicensePlateTextBox.Text
                );


            if (string.IsNullOrWhiteSpace(
                    licensePlate
                ))
            {
                SetCheckOutMessage(
                    "Vui lòng nhập biển số xe.",
                    false
                );

                return;
            }


            searchButton.IsEnabled =
                false;


            try
            {
                CheckOutSearchRow? result;

                string? slotNumber =
                    null;


                await _databaseGate.WaitAsync();


                try
                {
                    using SmartParkingDbContext db =
                        new SmartParkingDbContext();


                    result =
                        await (
                            from vehicle
                                in db.Vehicles
                                    .AsNoTracking()

                            join session
                                in db.ParkingSessions
                                    .AsNoTracking()

                                on vehicle.ID
                                equals session.VehicleID

                            where
                                vehicle.LicensePlate ==
                                licensePlate

                                &&
                                session.Status ==
                                ParkingSessionStatus.Active

                            select new CheckOutSearchRow
                            {
                                VehicleId =
                                    vehicle.ID,

                                LicensePlate =
                                    vehicle.LicensePlate,

                                VehicleType =
                                    vehicle.VehicleType,

                                SessionId =
                                    session.ID,

                                ParkingSlotId =
                                    session.ParkingSlot,

                                EntryTime =
                                    session.EntryTime
                            }
                        )
                        .FirstOrDefaultAsync();


                    if (result ==
                        null)
                    {
                        bool vehicleExists =
                            await db.Vehicles
                                .AsNoTracking()
                                .AnyAsync(
                                    item =>
                                        item.LicensePlate ==
                                        licensePlate
                                );


                        SetCheckOutMessage(
                            vehicleExists
                                ? "Phương tiện này hiện không có lượt gửi đang hoạt động."
                                : "Không tìm thấy phương tiện này.",
                            false
                        );

                        return;
                    }


                    slotNumber =
                        await db.ParkingSlots
                            .AsNoTracking()
                            .Where(
                                item =>
                                    item.ID ==
                                    result.ParkingSlotId
                            )
                            .Select(
                                item =>
                                    item.SlotNumber
                            )
                            .FirstOrDefaultAsync();
                }
                finally
                {
                    _databaseGate.Release();
                }


                if (result ==
                    null)
                {
                    return;
                }


                DateTime exitTime =
                    DateTime.Now;


                decimal fee =
                    CalculateFee(
                        result.VehicleType,
                        result.EntryTime,
                        exitTime
                    );


                _selectedCheckOutSession =
                    new ParkingSession
                    {
                        ID =
                            result.SessionId,

                        VehicleID =
                            result.VehicleId,

                        ParkingSlot =
                            result.ParkingSlotId,

                        EntryTime =
                            result.EntryTime,

                        Status =
                            ParkingSessionStatus.Active
                    };


                _selectedCheckOutExitTime =
                    exitTime;


                _selectedCheckOutFee =
                    fee;


                CheckOutPlateTextBlock.Text =
                    result.LicensePlate;


                CheckOutVehicleTypeTextBlock.Text =
                    result.VehicleType ==
                    VehicleType.Car
                        ? "Ô tô"
                        : "Xe máy";


                CheckOutSlotTextBlock.Text =
                    slotNumber
                    ??
                    "-";


                CheckOutEntryTimeTextBlock.Text =
                    result.EntryTime.ToString(
                        "dd/MM/yyyy HH:mm"
                    );


                CheckOutExitTimeTextBlock.Text =
                    exitTime.ToString(
                        "dd/MM/yyyy HH:mm"
                    );


                CheckOutFeeTextBlock.Text =
                    $"{fee:N0} đ";


                CheckOutEmptyBorder.Visibility =
                    Visibility.Collapsed;


                CheckOutDetailGrid.Visibility =
                    Visibility.Visible;


                CheckOutMessageTextBlock.Text =
                    string.Empty;
            }
            catch (Exception ex)
            {
                SetCheckOutMessage(
                    "Không thể tìm phương tiện: "
                    +
                    ex.Message,
                    false
                );
            }
            finally
            {
                searchButton.IsEnabled =
                    true;
            }
        }


        // =====================================================
        // CHECK-OUT CONFIRM
        // =====================================================

        private async void ConfirmCheckOutButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button confirmButton)
            {
                return;
            }


            if (_selectedCheckOutSession ==
                null)
            {
                SetCheckOutMessage(
                    "Chưa có phương tiện được chọn.",
                    false
                );

                return;
            }


            int sessionId =
                _selectedCheckOutSession.ID;


            DateTime exitTime =
                _selectedCheckOutExitTime
                ??
                DateTime.Now;


            decimal fee =
                _selectedCheckOutFee;


            string plate =
                CheckOutPlateTextBlock.Text;


            confirmButton.IsEnabled =
                false;


            try
            {
                await _databaseGate.WaitAsync();


                try
                {
                    using SmartParkingDbContext db =
                        new SmartParkingDbContext();


                    ParkingSession? session =
                        await db.ParkingSessions
                            .FirstOrDefaultAsync(
                                item =>
                                    item.ID ==
                                    sessionId
                            );


                    if (session ==
                        null)
                    {
                        SetCheckOutMessage(
                            "Không tìm thấy lượt gửi xe.",
                            false
                        );

                        return;
                    }


                    if (session.Status !=
                        ParkingSessionStatus.Active)
                    {
                        SetCheckOutMessage(
                            "Lượt gửi xe này đã được hoàn tất trước đó.",
                            false
                        );

                        return;
                    }


                    session.ExitTime =
                        exitTime;


                    session.Fee =
                        fee;


                    session.Status =
                        ParkingSessionStatus.Completed;


                    ParkingSlot? slot =
                        await db.ParkingSlots
                            .FirstOrDefaultAsync(
                                item =>
                                    item.ID ==
                                    session.ParkingSlot
                            );


                    if (slot !=
                        null)
                    {
                        slot.Status =
                            ParkingSlotStatus.Available;
                    }


                    bool paymentExists =
                        await db.Payments
                            .AnyAsync(
                                payment =>
                                    payment.ParkingSessionID ==
                                    session.ID
                            );


                    if (!paymentExists)
                    {
                        Payment payment =
                            new Payment
                            {
                                ParkingSessionID =
                                    session.ID,

                                Amount =
                                    session.Fee,

                                PaymentTime =
                                    null,

                                Status =
                                    PaymentStatus.Pending
                            };


                        db.Payments.Add(
                            payment
                        );
                    }


                    await db.SaveChangesAsync();
                }
                finally
                {
                    _databaseGate.Release();
                }


                SetCheckOutMessage(
                    $"Xe {plate} đã ra bãi. " +
                    "Hóa đơn đang chờ thanh toán.",
                    true
                );


                ResetCheckOutSelection(
                    keepMessage: true
                );


                CheckOutLicensePlateTextBox.Clear();


                await LoadDashboardAsync();
            }
            catch (Exception ex)
            {
                SetCheckOutMessage(
                    "Không thể hoàn tất xe ra: "
                    +
                    ex.Message,
                    false
                );
            }
            finally
            {
                confirmButton.IsEnabled =
                    true;
            }
        }


        // =====================================================
        // RESET CHECK-OUT
        // =====================================================

        private void ResetCheckOutSelection(
            bool keepMessage = false)
        {
            _selectedCheckOutSession =
                null;


            _selectedCheckOutExitTime =
                null;


            _selectedCheckOutFee =
                0;


            CheckOutDetailGrid.Visibility =
                Visibility.Collapsed;


            CheckOutEmptyBorder.Visibility =
                Visibility.Visible;


            if (!keepMessage)
            {
                CheckOutMessageTextBlock.Text =
                    string.Empty;
            }
        }


        private void SetCheckOutMessage(
            string message,
            bool success)
        {
            CheckOutMessageTextBlock.Text =
                message;


            CheckOutMessageTextBlock.Foreground =
                success
                    ? BrushFromHex(
                        "#15803D"
                    )
                    : BrushFromHex(
                        "#B91C1C"
                    );
        }


        // =====================================================
        // PRICING
        // =====================================================

        private static decimal CalculateFee(
            VehicleType vehicleType,
            DateTime entryTime,
            DateTime exitTime)
        {
            if (exitTime <
                entryTime)
            {
                throw new ArgumentException(
                    "Thời gian ra không thể nhỏ hơn thời gian vào."
                );
            }


            int nights =
                (
                    exitTime.Date -
                    entryTime.Date
                )
                .Days;


            if (vehicleType ==
                VehicleType.Motorcycle)
            {
                return nights ==
                       0
                    ? 5000m
                    : nights *
                      10000m;
            }


            return nights ==
                   0
                ? 30000m
                : nights *
                  60000m;
        }


        // =====================================================
        // UI HELPER
        // =====================================================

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
        // LOGOUT
        // =====================================================

        private void LogoutButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LogoutDialog dialog =
                new LogoutDialog
                {
                    Owner =
                        this
                };


            bool? result =
                dialog.ShowDialog();


            if (result !=
                true)
            {
                return;
            }


            MainWindow loginWindow =
                new MainWindow();


            // Phải mở Login trước khi đóng Dashboard.
            loginWindow.Show();


            System.Windows.Application.Current.MainWindow =
                loginWindow;


            Close();
        }


        // =====================================================
        // CLEANUP + DEFINITIVE EXIT
        // =====================================================

        protected override void OnClosed(
            EventArgs e)
        {
            _isDisposed =
                true;


            Loaded -=
                DashboardWindow_Loaded;


            try
            {
                if (HistoryPageControl
                    is IDisposable historyDisposable)
                {
                    historyDisposable.Dispose();
                }


                if (PaymentPageControl
                    is IDisposable paymentDisposable)
                {
                    paymentDisposable.Dispose();
                }


                if (RevenueReportPageControl
                    is IDisposable revenueDisposable)
                {
                    revenueDisposable.Dispose();
                }


                if (UserManagementPageControl
                    is IDisposable userDisposable)
                {
                    userDisposable.Dispose();
                }
            }
            catch
            {
                // Không chặn quá trình đóng app.
            }


            try
            {
                _databaseGate.Dispose();
            }
            catch
            {
                // Không chặn quá trình đóng app.
            }


            base.OnClosed(
                e
            );


            // =================================================
            // KIỂM TRA CÓ PHẢI LOGOUT KHÔNG
            // =================================================

            bool loginWindowIsOpen =
                System.Windows.Application.Current.Windows
                    .OfType<MainWindow>()
                    .Any(
                        window =>
                            window.IsVisible
                    );


            if (loginWindowIsOpen)
            {
                // Logout:
                // LoginWindow vẫn mở nên không tắt app.
                return;
            }


            // =================================================
            // BẤM X DASHBOARD
            // =================================================

            try
            {
                System.Windows.Application.Current.Shutdown();
            }
            finally
            {
                // Đảm bảo MQTT / native thread còn sót
                // không giữ process và DLL.
                Environment.Exit(
                    0
                );
            }
        }


        // =====================================================
        // INTERNAL DASHBOARD MODEL
        // =====================================================

        private sealed class ActiveParkingRow
        {
            public int SessionId
            {
                get;
                init;
            }


            public int VehicleId
            {
                get;
                init;
            }


            public int ParkingSlotId
            {
                get;
                init;
            }


            public DateTime EntryTime
            {
                get;
                init;
            }


            public string LicensePlate
            {
                get;
                init;
            } = string.Empty;


            public VehicleType VehicleType
            {
                get;
                init;
            }
        }


        // =====================================================
        // INTERNAL CHECK-OUT MODEL
        // =====================================================

        private sealed class CheckOutSearchRow
        {
            public int VehicleId
            {
                get;
                init;
            }


            public string LicensePlate
            {
                get;
                init;
            } = string.Empty;


            public VehicleType VehicleType
            {
                get;
                init;
            }


            public int SessionId
            {
                get;
                init;
            }


            public int ParkingSlotId
            {
                get;
                init;
            }


            public DateTime EntryTime
            {
                get;
                init;
            }
        }
    }
}
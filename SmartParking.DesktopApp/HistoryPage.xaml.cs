using System;
using System.Collections.Generic;
using System.Linq;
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
    public partial class HistoryPage : UserControl, IDisposable
    {
        private readonly SmartParkingDbContext _db;

        private bool _isDisposed;

        private bool _isRefreshing;


        // =====================================================
        // CACHE
        // =====================================================

        private List<ParkingSession> _cachedSessions =
            new List<ParkingSession>();


        private List<Vehicle> _cachedVehicles =
            new List<Vehicle>();


        private List<ParkingSlot> _cachedSlots =
            new List<ParkingSlot>();


        private List<Payment> _cachedPayments =
            new List<Payment>();


        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public HistoryPage()
        {
            InitializeComponent();


            _db =
                new SmartParkingDbContext();


            Loaded +=
                HistoryPage_Loaded;


            IsVisibleChanged +=
                HistoryPage_IsVisibleChanged;
        }


        // =====================================================
        // EVENTS
        // =====================================================

        private async void HistoryPage_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            // Page đang Collapsed thì không query Aiven.
            if (IsVisible &&
                !_isDisposed)
            {
                await RefreshDataAsync();
            }
        }


        private async void HistoryPage_IsVisibleChanged(
            object sender,
            DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible &&
                IsLoaded &&
                !_isDisposed)
            {
                await RefreshDataAsync();
            }
        }


        private async void RefreshHistoryButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            await RefreshDataAsync();
        }


        private void SearchLicensePlateTextBox_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            // Chỉ lọc dữ liệu cache trong RAM.
            // Không gọi MySQL khi user đang gõ.
            RefreshRows();
        }


        private void StatusFilterComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            RefreshRows();
        }


        private void TimeFilterComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            RefreshRows();
        }


        // =====================================================
        // REFRESH DATABASE
        // =====================================================

        private async Task RefreshDataAsync()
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


                _cachedSessions =
                    await _db.ParkingSessions
                        .AsNoTracking()
                        .ToListAsync();


                _cachedVehicles =
                    await _db.Vehicles
                        .AsNoTracking()
                        .ToListAsync();


                _cachedSlots =
                    await _db.ParkingSlots
                        .AsNoTracking()
                        .ToListAsync();


                _cachedPayments =
                    await _db.Payments
                        .AsNoTracking()
                        .ToListAsync();


                // =================================================
                // SUMMARY
                // =================================================

                TotalSessionsTextBlock.Text =
                    _cachedSessions.Count
                        .ToString();


                ActiveSessionsTextBlock.Text =
                    _cachedSessions.Count(
                        session =>
                            session.Status ==
                            ParkingSessionStatus.Active
                    )
                    .ToString();


                CompletedSessionsTextBlock.Text =
                    _cachedSessions.Count(
                        session =>
                            session.Status ==
                            ParkingSessionStatus.Completed
                    )
                    .ToString();


                RefreshRows();
            }
            catch (Exception ex)
            {
                if (!_isDisposed)
                {
                    MessageBox.Show(
                        "Không thể tải lịch sử gửi xe.\n\n"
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
        // FILTER CACHE
        // =====================================================

        private void RefreshRows()
        {
            if (_isDisposed ||
                HistoryRowsPanel ==
                null)
            {
                return;
            }


            try
            {
                string searchText =
                    SearchLicensePlateTextBox?
                        .Text
                        .Trim()
                        .ToUpperInvariant()
                    ??
                    string.Empty;


                string statusFilter =
                    GetSelectedTag(
                        StatusFilterComboBox
                    );


                string timeFilter =
                    GetSelectedTag(
                        TimeFilterComboBox
                    );


                Dictionary<int, Vehicle> vehicleMap =
                    _cachedVehicles
                        .ToDictionary(
                            item =>
                                item.ID
                        );


                Dictionary<int, ParkingSlot> slotMap =
                    _cachedSlots
                        .ToDictionary(
                            item =>
                                item.ID
                        );


                Dictionary<int, Payment> paymentMap =
                    _cachedPayments
                        .GroupBy(
                            item =>
                                item.ParkingSessionID
                        )
                        .ToDictionary(
                            group =>
                                group.Key,

                            group =>
                                group
                                    .OrderByDescending(
                                        item =>
                                            item.ID
                                    )
                                    .First()
                        );


                IEnumerable<ParkingSession> query =
                    _cachedSessions;


                // =================================================
                // SEARCH
                // =================================================

                if (!string.IsNullOrWhiteSpace(
                        searchText
                    ))
                {
                    query =
                        query.Where(
                            session =>
                            {
                                if (!vehicleMap.TryGetValue(
                                        session.VehicleID,
                                        out Vehicle? vehicle
                                    ))
                                {
                                    return false;
                                }


                                return vehicle
                                    .LicensePlate
                                    .ToUpperInvariant()
                                    .Contains(
                                        searchText
                                    );
                            }
                        );
                }


                // =================================================
                // STATUS
                // =================================================

                if (statusFilter ==
                    "Active")
                {
                    query =
                        query.Where(
                            session =>
                                session.Status ==
                                ParkingSessionStatus.Active
                        );
                }
                else if (statusFilter ==
                         "Completed")
                {
                    query =
                        query.Where(
                            session =>
                                session.Status ==
                                ParkingSessionStatus.Completed
                        );
                }


                // =================================================
                // TIME
                // =================================================

                DateTime now =
                    DateTime.Now;


                if (timeFilter ==
                    "Today")
                {
                    DateTime start =
                        now.Date;


                    query =
                        query.Where(
                            session =>
                                session.EntryTime >=
                                start
                        );
                }
                else if (timeFilter ==
                         "7Days")
                {
                    DateTime start =
                        now.Date.AddDays(
                            -6
                        );


                    query =
                        query.Where(
                            session =>
                                session.EntryTime >=
                                start
                        );
                }
                else if (timeFilter ==
                         "30Days")
                {
                    DateTime start =
                        now.Date.AddDays(
                            -29
                        );


                    query =
                        query.Where(
                            session =>
                                session.EntryTime >=
                                start
                        );
                }


                List<ParkingSession> filteredSessions =
                    query
                        .OrderByDescending(
                            session =>
                                session.EntryTime
                        )
                        .ToList();


                HistoryRowsPanel.Children.Clear();


                foreach (ParkingSession session
                         in filteredSessions)
                {
                    vehicleMap.TryGetValue(
                        session.VehicleID,
                        out Vehicle? vehicle
                    );


                    slotMap.TryGetValue(
                        session.ParkingSlot,
                        out ParkingSlot? slot
                    );


                    paymentMap.TryGetValue(
                        session.ID,
                        out Payment? payment
                    );


                    HistoryRowsPanel.Children.Add(
                        CreateHistoryRow(
                            session,
                            vehicle,
                            slot,
                            payment
                        )
                    );
                }


                ResultCountTextBlock.Text =
                    $"{filteredSessions.Count} kết quả";


                EmptyHistoryBorder.Visibility =
                    filteredSessions.Count ==
                    0
                        ? Visibility.Visible
                        : Visibility.Collapsed;
            }
            catch
            {
                // Không popup liên tục khi user đang gõ.
            }
        }


        // =====================================================
        // CREATE ROW
        // =====================================================

        private Border CreateHistoryRow(
            ParkingSession session,
            Vehicle? vehicle,
            ParkingSlot? slot,
            Payment? payment)
        {
            Border rowBorder =
                new Border
                {
                    Background =
                        Brushes.White,

                    BorderBrush =
                        new SolidColorBrush(
                            Color.FromRgb(
                                238,
                                241,
                                245
                            )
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


            rowBorder.MouseEnter +=
                (_, _) =>
                {
                    rowBorder.Background =
                        new SolidColorBrush(
                            Color.FromRgb(
                                248,
                                250,
                                252
                            )
                        );
                };


            rowBorder.MouseLeave +=
                (_, _) =>
                {
                    rowBorder.Background =
                        Brushes.White;
                };


            Grid grid =
                new Grid();


            AddColumns(
                grid
            );


            TextBlock plateText =
                CreateTextCell(
                    vehicle?.LicensePlate
                    ??
                    "-",
                    12,
                    FontWeights.Bold,
                    "#111827"
                );


            Grid.SetColumn(
                plateText,
                0
            );


            grid.Children.Add(
                plateText
            );


            Border vehicleBadge =
                CreateVehicleBadge(
                    vehicle?.VehicleType
                );


            Grid.SetColumn(
                vehicleBadge,
                1
            );


            grid.Children.Add(
                vehicleBadge
            );


            TextBlock slotText =
                CreateTextCell(
                    slot?.SlotNumber
                    ??
                    "-",
                    11,
                    FontWeights.SemiBold,
                    "#344054"
                );


            Grid.SetColumn(
                slotText,
                2
            );


            grid.Children.Add(
                slotText
            );


            TextBlock entryText =
                CreateTextCell(
                    session.EntryTime.ToString(
                        "dd/MM/yyyy HH:mm"
                    ),
                    10,
                    FontWeights.Normal,
                    "#475467"
                );


            Grid.SetColumn(
                entryText,
                3
            );


            grid.Children.Add(
                entryText
            );


            TextBlock exitText =
                CreateTextCell(
                    session.ExitTime
                        ?.ToString(
                            "dd/MM/yyyy HH:mm"
                        )
                    ??
                    "—",
                    10,
                    FontWeights.Normal,
                    "#475467"
                );


            Grid.SetColumn(
                exitText,
                4
            );


            grid.Children.Add(
                exitText
            );


            TextBlock feeText =
                CreateTextCell(
                    session.Status ==
                    ParkingSessionStatus.Active
                        ? "—"
                        : $"{session.Fee:N0} đ",
                    10,
                    FontWeights.SemiBold,
                    "#344054"
                );


            Grid.SetColumn(
                feeText,
                5
            );


            grid.Children.Add(
                feeText
            );


            Border parkingBadge =
                CreateParkingStatusBadge(
                    session.Status
                );


            Grid.SetColumn(
                parkingBadge,
                6
            );


            grid.Children.Add(
                parkingBadge
            );


            Border paymentBadge =
                CreatePaymentStatusBadge(
                    session,
                    payment
                );


            Grid.SetColumn(
                paymentBadge,
                7
            );


            grid.Children.Add(
                paymentBadge
            );


            rowBorder.Child =
                grid;


            return rowBorder;
        }


        private static void AddColumns(
            Grid grid)
        {
            double[] widths =
            {
                1.2,
                0.85,
                0.62,
                1.25,
                1.25,
                0.85,
                0.95,
                1.05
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
        }


        // =====================================================
        // BADGES
        // =====================================================

        private static Border CreateVehicleBadge(
            VehicleType? vehicleType)
        {
            bool isCar =
                vehicleType ==
                VehicleType.Car;


            return CreateBadge(
                isCar
                    ? "Ô tô"
                    : "Xe máy",
                isCar
                    ? "#EEF2FF"
                    : "#F3E8FF",
                isCar
                    ? "#4F46E5"
                    : "#7E22CE"
            );
        }


        private static Border CreateParkingStatusBadge(
            ParkingSessionStatus status)
        {
            if (status ==
                ParkingSessionStatus.Active)
            {
                return CreateBadge(
                    "Đang gửi",
                    "#EFF6FF",
                    "#2563EB"
                );
            }


            return CreateBadge(
                "Đã ra",
                "#F2F4F7",
                "#475467"
            );
        }


        private static Border CreatePaymentStatusBadge(
            ParkingSession session,
            Payment? payment)
        {
            if (session.Status ==
                ParkingSessionStatus.Active)
            {
                return CreateBadge(
                    "Chưa phát sinh",
                    "#F8FAFC",
                    "#667085"
                );
            }


            if (payment ==
                null)
            {
                return CreateBadge(
                    "Chờ thanh toán",
                    "#FFF7ED",
                    "#C2410C"
                );
            }


            if (payment.Status ==
                PaymentStatus.Paid)
            {
                return CreateBadge(
                    "Đã trả",
                    "#ECFDF3",
                    "#15803D"
                );
            }


            if (payment.Status ==
                PaymentStatus.Cancelled)
            {
                return CreateBadge(
                    "Đã hủy",
                    "#FEF2F2",
                    "#B91C1C"
                );
            }


            return CreateBadge(
                "Chờ thanh toán",
                "#FFF7ED",
                "#C2410C"
            );
        }


        private static Border CreateBadge(
            string text,
            string background,
            string foreground)
        {
            Border border =
                new Border
                {
                    Background =
                        new SolidColorBrush(
                            (Color)
                            ColorConverter.ConvertFromString(
                                background
                            )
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


            border.Child =
                new TextBlock
                {
                    Text =
                        text,

                    FontSize =
                        9,

                    FontWeight =
                        FontWeights.SemiBold,

                    Foreground =
                        new SolidColorBrush(
                            (Color)
                            ColorConverter.ConvertFromString(
                                foreground
                            )
                        )
                };


            return border;
        }


        private static TextBlock CreateTextCell(
            string text,
            double size,
            FontWeight weight,
            string foreground)
        {
            return new TextBlock
            {
                Text =
                    text,

                FontSize =
                    size,

                FontWeight =
                    weight,

                Foreground =
                    new SolidColorBrush(
                        (Color)
                        ColorConverter.ConvertFromString(
                            foreground
                        )
                    ),

                VerticalAlignment =
                    VerticalAlignment.Center,

                TextTrimming =
                    TextTrimming.CharacterEllipsis,

                Margin =
                    new Thickness(
                        0,
                        0,
                        8,
                        0
                    )
            };
        }


        // =====================================================
        // FILTER
        // =====================================================

        private static string GetSelectedTag(
            ComboBox? comboBox)
        {
            if (comboBox?.SelectedItem
                is ComboBoxItem item)
            {
                return item.Tag
                    ?.ToString()
                    ??
                    "All";
            }


            return "All";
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
                HistoryPage_Loaded;


            IsVisibleChanged -=
                HistoryPage_IsVisibleChanged;


            _db.Dispose();
        }
    }
}
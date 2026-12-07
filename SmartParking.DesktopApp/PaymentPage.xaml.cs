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
    public partial class PaymentPage : UserControl, IDisposable
    {
        private readonly SmartParkingDbContext _db;

        private bool _isDisposed;

        private bool _isRefreshing;


        // =====================================================
        // CACHE
        // =====================================================

        private List<Payment> _cachedPayments =
            new List<Payment>();


        private List<ParkingSession> _cachedSessions =
            new List<ParkingSession>();


        private List<Vehicle> _cachedVehicles =
            new List<Vehicle>();


        private List<ParkingSlot> _cachedSlots =
            new List<ParkingSlot>();


        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public PaymentPage()
        {
            InitializeComponent();


            _db =
                new SmartParkingDbContext();


            Loaded +=
                PaymentPage_Loaded;


            IsVisibleChanged +=
                PaymentPage_IsVisibleChanged;
        }


        // =====================================================
        // EVENTS
        // =====================================================

        private async void PaymentPage_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            if (IsVisible &&
                !_isDisposed)
            {
                await RefreshDataAsync();
            }
        }


        private async void PaymentPage_IsVisibleChanged(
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


        private async void RefreshPaymentButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            await RefreshDataAsync();
        }


        private void PaymentSearchTextBox_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            RefreshRows();
        }


        private void PaymentStatusComboBox_SelectionChanged(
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


                _cachedPayments =
                    await _db.Payments
                        .AsNoTracking()
                        .ToListAsync();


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


                TotalPaymentsTextBlock.Text =
                    _cachedPayments.Count
                        .ToString();


                PendingPaymentsTextBlock.Text =
                    _cachedPayments.Count(
                        payment =>
                            payment.Status ==
                            PaymentStatus.Pending
                    )
                    .ToString();


                decimal paidRevenue =
                    _cachedPayments
                        .Where(
                            payment =>
                                payment.Status ==
                                PaymentStatus.Paid
                        )
                        .Sum(
                            payment =>
                                payment.Amount
                        );


                PaidRevenueTextBlock.Text =
                    $"{paidRevenue:N0} đ";


                RefreshRows();
            }
            catch (Exception ex)
            {
                if (!_isDisposed)
                {
                    MessageBox.Show(
                        "Không thể tải dữ liệu thanh toán.\n\n"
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
                PaymentRowsPanel ==
                null)
            {
                return;
            }


            try
            {
                string searchText =
                    PaymentSearchTextBox?
                        .Text
                        .Trim()
                        .ToUpperInvariant()
                    ??
                    string.Empty;


                string statusFilter =
                    GetSelectedTag(
                        PaymentStatusComboBox
                    );


                Dictionary<int, ParkingSession> sessionMap =
                    _cachedSessions
                        .ToDictionary(
                            item =>
                                item.ID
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


                IEnumerable<Payment> query =
                    _cachedPayments;


                if (statusFilter ==
                    "Pending")
                {
                    query =
                        query.Where(
                            payment =>
                                payment.Status ==
                                PaymentStatus.Pending
                        );
                }
                else if (statusFilter ==
                         "Paid")
                {
                    query =
                        query.Where(
                            payment =>
                                payment.Status ==
                                PaymentStatus.Paid
                        );
                }


                if (!string.IsNullOrWhiteSpace(
                        searchText
                    ))
                {
                    query =
                        query.Where(
                            payment =>
                            {
                                if (!sessionMap.TryGetValue(
                                        payment.ParkingSessionID,
                                        out ParkingSession? session
                                    ))
                                {
                                    return false;
                                }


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


                List<Payment> filteredPayments =
                    query
                        .OrderByDescending(
                            payment =>
                            {
                                if (sessionMap.TryGetValue(
                                        payment.ParkingSessionID,
                                        out ParkingSession? session
                                    ))
                                {
                                    return session.ExitTime
                                           ??
                                           session.EntryTime;
                                }


                                return DateTime.MinValue;
                            }
                        )
                        .ToList();


                PaymentRowsPanel.Children.Clear();


                foreach (Payment payment
                         in filteredPayments)
                {
                    sessionMap.TryGetValue(
                        payment.ParkingSessionID,
                        out ParkingSession? session
                    );


                    Vehicle? vehicle =
                        null;


                    ParkingSlot? slot =
                        null;


                    if (session !=
                        null)
                    {
                        vehicleMap.TryGetValue(
                            session.VehicleID,
                            out vehicle
                        );


                        slotMap.TryGetValue(
                            session.ParkingSlot,
                            out slot
                        );
                    }


                    PaymentRowsPanel.Children.Add(
                        CreatePaymentRow(
                            payment,
                            session,
                            vehicle,
                            slot
                        )
                    );
                }


                PaymentResultCountTextBlock.Text =
                    $"{filteredPayments.Count} hóa đơn";


                EmptyPaymentsBorder.Visibility =
                    filteredPayments.Count ==
                    0
                        ? Visibility.Visible
                        : Visibility.Collapsed;
            }
            catch
            {
                // Không popup liên tục khi user gõ.
            }
        }


        // =====================================================
        // CREATE ROW
        // =====================================================

        private Border CreatePaymentRow(
            Payment payment,
            ParkingSession? session,
            Vehicle? vehicle,
            ParkingSlot? slot)
        {
            Border row =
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


            row.MouseEnter +=
                (_, _) =>
                {
                    row.Background =
                        new SolidColorBrush(
                            Color.FromRgb(
                                248,
                                250,
                                252
                            )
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


            AddColumns(
                grid
            );


            TextBlock plate =
                CreateTextCell(
                    vehicle?.LicensePlate
                    ??
                    "-",
                    12,
                    FontWeights.Bold,
                    "#111827"
                );


            Grid.SetColumn(
                plate,
                0
            );


            grid.Children.Add(
                plate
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


            TextBlock exitTime =
                CreateTextCell(
                    session?.ExitTime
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
                exitTime,
                3
            );


            grid.Children.Add(
                exitTime
            );


            TextBlock amount =
                CreateTextCell(
                    $"{payment.Amount:N0} đ",
                    11,
                    FontWeights.SemiBold,
                    "#111827"
                );


            Grid.SetColumn(
                amount,
                4
            );


            grid.Children.Add(
                amount
            );


            Border statusBadge =
                CreatePaymentStatusBadge(
                    payment.Status
                );


            Grid.SetColumn(
                statusBadge,
                5
            );


            grid.Children.Add(
                statusBadge
            );


            FrameworkElement actionElement;


            if (payment.Status ==
                PaymentStatus.Pending)
            {
                Button payButton =
                    new Button
                    {
                        Content =
                            "Thanh toán",

                        Tag =
                            payment.ID,

                        HorizontalAlignment =
                            HorizontalAlignment.Left,

                        Style =
                            FindResource(
                                "PaymentActionButtonStyle"
                            )
                            as Style
                    };


                payButton.Click +=
                    PaymentActionButton_Click;


                actionElement =
                    payButton;
            }
            else if (payment.Status ==
                     PaymentStatus.Paid)
            {
                actionElement =
                    new TextBlock
                    {
                        Text =
                            "Hoàn tất",

                        FontSize =
                            9,

                        FontWeight =
                            FontWeights.SemiBold,

                        Foreground =
                            new SolidColorBrush(
                                Color.FromRgb(
                                    21,
                                    128,
                                    61
                                )
                            ),

                        VerticalAlignment =
                            VerticalAlignment.Center
                    };
            }
            else
            {
                actionElement =
                    new TextBlock
                    {
                        Text =
                            "Đã hủy",

                        FontSize =
                            9,

                        Foreground =
                            new SolidColorBrush(
                                Color.FromRgb(
                                    152,
                                    162,
                                    179
                                )
                            ),

                        VerticalAlignment =
                            VerticalAlignment.Center
                    };
            }


            Grid.SetColumn(
                actionElement,
                6
            );


            grid.Children.Add(
                actionElement
            );


            row.Child =
                grid;


            return row;
        }


        private static void AddColumns(
            Grid grid)
        {
            double[] widths =
            {
                1.15,
                0.85,
                0.65,
                1.25,
                0.95,
                1.05,
                0.9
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
        // PAYMENT
        // =====================================================

        private async void PaymentActionButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not int paymentId)
            {
                return;
            }


            button.IsEnabled =
                false;


            try
            {
                Payment? payment =
                    await _db.Payments
                        .FirstOrDefaultAsync(
                            item =>
                                item.ID ==
                                paymentId
                        );


                if (payment ==
                    null)
                {
                    MessageBox.Show(
                        "Không tìm thấy hóa đơn.",
                        "Smart Parking",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );

                    return;
                }


                if (payment.Status !=
                    PaymentStatus.Pending)
                {
                    await RefreshDataAsync();

                    return;
                }


                ParkingSession? session =
                    await _db.ParkingSessions
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            item =>
                                item.ID ==
                                payment.ParkingSessionID
                        );


                if (session ==
                    null)
                {
                    MessageBox.Show(
                        "Không tìm thấy lượt gửi xe của hóa đơn.",
                        "Smart Parking",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );

                    return;
                }


                Vehicle? vehicle =
                    await _db.Vehicles
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            item =>
                                item.ID ==
                                session.VehicleID
                        );


                string licensePlate =
                    vehicle?.LicensePlate
                    ??
                    "Không xác định";


                PaymentConfirmDialog dialog =
                    new PaymentConfirmDialog(
                        licensePlate,
                        payment.Amount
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


                payment.Status =
                    PaymentStatus.Paid;


                payment.PaymentTime =
                    DateTime.Now;


                await _db.SaveChangesAsync();


                await RefreshDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể hoàn tất thanh toán.\n\n"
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


        private static Border CreatePaymentStatusBadge(
            PaymentStatus status)
        {
            if (status ==
                PaymentStatus.Paid)
            {
                return CreateBadge(
                    "Đã thanh toán",
                    "#ECFDF3",
                    "#15803D"
                );
            }


            if (status ==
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
                    BrushFromHex(
                        foreground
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
                PaymentPage_Loaded;


            IsVisibleChanged -=
                PaymentPage_IsVisibleChanged;


            _db.Dispose();
        }
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

using Microsoft.EntityFrameworkCore;

using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;
using SmartParking.Infrastructure.Data;

namespace SmartParking.DesktopApp
{
    public partial class RevenueReportPage : UserControl, IDisposable
    {
        private readonly SmartParkingDbContext _db;

        private bool _isDisposed;

        private bool _isRefreshing;


        // =====================================================
        // CACHE
        // =====================================================

        private List<Payment> _cachedPaidPayments =
            new List<Payment>();


        private List<ParkingSession> _cachedSessions =
            new List<ParkingSession>();


        private List<Vehicle> _cachedVehicles =
            new List<Vehicle>();


        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public RevenueReportPage()
        {
            InitializeComponent();


            _db =
                new SmartParkingDbContext();


            Loaded +=
                RevenueReportPage_Loaded;


            IsVisibleChanged +=
                RevenueReportPage_IsVisibleChanged;


            ChartScrollViewer.PreviewMouseWheel +=
                ChartScrollViewer_PreviewMouseWheel;
        }


        // =====================================================
        // EVENTS
        // =====================================================

        private async void RevenueReportPage_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            if (IsVisible &&
                !_isDisposed)
            {
                await RefreshReportAsync();
            }
        }


        private async void RevenueReportPage_IsVisibleChanged(
            object sender,
            DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible &&
                IsLoaded &&
                !_isDisposed)
            {
                await RefreshReportAsync();
            }
        }


        private void PeriodComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (IsLoaded &&
                !_isRefreshing)
            {
                // Chỉ render cache.
                // Không gọi Aiven lại.
                RenderReportFromCache();
            }
        }


        // =====================================================
        // MOUSE WHEEL
        // =====================================================

        private void ChartScrollViewer_PreviewMouseWheel(
            object sender,
            MouseWheelEventArgs e)
        {
            if (sender is not ScrollViewer scrollViewer)
            {
                return;
            }


            double move =
                e.Delta >
                0
                    ? -80
                    : 80;


            scrollViewer.ScrollToHorizontalOffset(
                scrollViewer.HorizontalOffset
                +
                move
            );


            e.Handled =
                true;
        }


        // =====================================================
        // DATABASE
        // =====================================================

        private async Task RefreshReportAsync()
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


                _cachedPaidPayments =
                    await _db.Payments
                        .AsNoTracking()
                        .Where(
                            payment =>
                                payment.Status ==
                                PaymentStatus.Paid
                                &&
                                payment.PaymentTime !=
                                null
                        )
                        .ToListAsync();


                _cachedSessions =
                    await _db.ParkingSessions
                        .AsNoTracking()
                        .ToListAsync();


                _cachedVehicles =
                    await _db.Vehicles
                        .AsNoTracking()
                        .ToListAsync();


                RenderReportFromCache();
            }
            catch (Exception ex)
            {
                if (!_isDisposed)
                {
                    MessageBox.Show(
                        "Không thể tải báo cáo doanh thu.\n\n"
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
        // RENDER CACHE
        // =====================================================

        private void RenderReportFromCache()
        {
            if (_isDisposed)
            {
                return;
            }


            string period =
                GetSelectedPeriod();


            DateTime now =
                DateTime.Now;


            DateTime? startDate =
                GetStartDate(
                    period,
                    now
                );


            List<Payment> selectedPayments =
                _cachedPaidPayments
                    .Where(
                        payment =>
                            !startDate.HasValue
                            ||
                            payment.PaymentTime!.Value >=
                            startDate.Value
                    )
                    .OrderBy(
                        payment =>
                            payment.PaymentTime
                    )
                    .ToList();


            decimal periodRevenue =
                selectedPayments.Sum(
                    payment =>
                        payment.Amount
                );


            int invoiceCount =
                selectedPayments.Count;


            decimal average =
                invoiceCount ==
                0
                    ? 0
                    : periodRevenue /
                      invoiceCount;


            decimal todayRevenue =
                _cachedPaidPayments
                    .Where(
                        payment =>
                            payment.PaymentTime!.Value.Date ==
                            now.Date
                    )
                    .Sum(
                        payment =>
                            payment.Amount
                    );


            PeriodRevenueTextBlock.Text =
                $"{periodRevenue:N0} đ";


            PaidInvoiceCountTextBlock.Text =
                invoiceCount.ToString();


            AverageRevenueTextBlock.Text =
                $"{average:N0} đ";


            TodayRevenueTextBlock.Text =
                $"{todayRevenue:N0} đ";


            UpdatePeriodDescription(
                period
            );


            UpdateVehicleBreakdown(
                selectedPayments
            );


            List<DailyRevenueRow> dailyRows =
                BuildDailyRows(
                    selectedPayments,
                    period,
                    now
                );


            BuildChart(
                dailyRows
            );


            BuildDailyTable(
                dailyRows
            );
        }


        // =====================================================
        // VEHICLE BREAKDOWN
        // =====================================================

        private void UpdateVehicleBreakdown(
            List<Payment> payments)
        {
            Dictionary<int, ParkingSession> sessionMap =
                _cachedSessions
                    .ToDictionary(
                        session =>
                            session.ID
                    );


            Dictionary<int, Vehicle> vehicleMap =
                _cachedVehicles
                    .ToDictionary(
                        vehicle =>
                            vehicle.ID
                    );


            int motorcycleCount =
                0;


            decimal motorcycleRevenue =
                0;


            int carCount =
                0;


            decimal carRevenue =
                0;


            foreach (Payment payment
                     in payments)
            {
                if (!sessionMap.TryGetValue(
                        payment.ParkingSessionID,
                        out ParkingSession? session
                    ))
                {
                    continue;
                }


                if (!vehicleMap.TryGetValue(
                        session.VehicleID,
                        out Vehicle? vehicle
                    ))
                {
                    continue;
                }


                if (vehicle.VehicleType ==
                    VehicleType.Car)
                {
                    carCount++;


                    carRevenue +=
                        payment.Amount;
                }
                else
                {
                    motorcycleCount++;


                    motorcycleRevenue +=
                        payment.Amount;
                }
            }


            MotorcycleCountTextBlock.Text =
                $"{motorcycleCount} hóa đơn";


            MotorcycleRevenueTextBlock.Text =
                $"{motorcycleRevenue:N0} đ";


            CarCountTextBlock.Text =
                $"{carCount} hóa đơn";


            CarRevenueTextBlock.Text =
                $"{carRevenue:N0} đ";
        }


        // =====================================================
        // DAILY ROWS
        // =====================================================

        private static List<DailyRevenueRow> BuildDailyRows(
            List<Payment> payments,
            string period,
            DateTime now)
        {
            Dictionary<DateTime, List<Payment>> grouped =
                payments
                    .GroupBy(
                        payment =>
                            payment.PaymentTime!.Value.Date
                    )
                    .ToDictionary(
                        group =>
                            group.Key,

                        group =>
                            group.ToList()
                    );


            List<DailyRevenueRow> rows =
                new List<DailyRevenueRow>();


            if (period ==
                "Today")
            {
                AddDate(
                    rows,
                    grouped,
                    now.Date
                );
            }
            else if (period ==
                     "7Days")
            {
                for (int i =
                         6;
                     i >=
                     0;
                     i--)
                {
                    AddDate(
                        rows,
                        grouped,
                        now.Date.AddDays(
                            -i
                        )
                    );
                }
            }
            else if (period ==
                     "30Days")
            {
                for (int i =
                         29;
                     i >=
                     0;
                     i--)
                {
                    AddDate(
                        rows,
                        grouped,
                        now.Date.AddDays(
                            -i
                        )
                    );
                }
            }
            else
            {
                rows =
                    grouped
                        .OrderBy(
                            item =>
                                item.Key
                        )
                        .Select(
                            item =>
                                new DailyRevenueRow
                                {
                                    Date =
                                        item.Key,

                                    Count =
                                        item.Value.Count,

                                    Revenue =
                                        item.Value.Sum(
                                            payment =>
                                                payment.Amount
                                        )
                                }
                        )
                        .ToList();
            }


            return rows;
        }


        private static void AddDate(
            List<DailyRevenueRow> rows,
            Dictionary<DateTime, List<Payment>> grouped,
            DateTime date)
        {
            grouped.TryGetValue(
                date,
                out List<Payment>? payments
            );


            rows.Add(
                new DailyRevenueRow
                {
                    Date =
                        date,

                    Count =
                        payments?.Count
                        ??
                        0,

                    Revenue =
                        payments?.Sum(
                            payment =>
                                payment.Amount
                        )
                        ??
                        0
                }
            );
        }


        // =====================================================
        // CHART
        // =====================================================

        private void BuildChart(
            List<DailyRevenueRow> dailyRows)
        {
            DailyColumnChartPanel.Children.Clear();


            List<DailyRevenueRow> chartRows =
                dailyRows
                    .TakeLast(
                        14
                    )
                    .ToList();


            bool hasRevenue =
                chartRows.Any(
                    row =>
                        row.Revenue >
                        0
                );


            EmptyChartBorder.Visibility =
                hasRevenue
                    ? Visibility.Collapsed
                    : Visibility.Visible;


            ChartScrollViewer.Visibility =
                hasRevenue
                    ? Visibility.Visible
                    : Visibility.Collapsed;


            if (!hasRevenue)
            {
                return;
            }


            decimal maxRevenue =
                chartRows
                    .Where(
                        row =>
                            row.Revenue >
                            0
                    )
                    .Max(
                        row =>
                            row.Revenue
                    );


            foreach (DailyRevenueRow row
                     in chartRows)
            {
                bool hasMoney =
                    row.Revenue >
                    0;


                StackPanel column =
                    new StackPanel
                    {
                        Width =
                            70,

                        Margin =
                            new Thickness(
                                3,
                                0,
                                3,
                                0
                            ),

                        VerticalAlignment =
                            VerticalAlignment.Bottom
                    };


                TextBlock amountText =
                    new TextBlock
                    {
                        Text =
                            hasMoney
                                ? FormatCompactMoney(
                                    row.Revenue
                                )
                                : string.Empty,

                        FontSize =
                            8,

                        Foreground =
                            BrushFromHex(
                                "#667085"
                            ),

                        TextAlignment =
                            TextAlignment.Center,

                        Height =
                            18,

                        VerticalAlignment =
                            VerticalAlignment.Bottom
                    };


                column.Children.Add(
                    amountText
                );


                Grid barArea =
                    new Grid
                    {
                        Width =
                            34,

                        Height =
                            142,

                        HorizontalAlignment =
                            HorizontalAlignment.Center,

                        VerticalAlignment =
                            VerticalAlignment.Bottom
                    };


                if (hasMoney)
                {
                    double barHeight =
                        Math.Max(
                            12,

                            (double)
                            (
                                row.Revenue /
                                maxRevenue
                            )
                            *
                            130
                        );


                    Border bar =
                        new Border
                        {
                            Width =
                                34,

                            Height =
                                barHeight,

                            Background =
                                BrushFromHex(
                                    "#6366F1"
                                ),

                            CornerRadius =
                                new CornerRadius(
                                    7
                                ),

                            HorizontalAlignment =
                                HorizontalAlignment.Center,

                            VerticalAlignment =
                                VerticalAlignment.Bottom
                        };


                    bar.ToolTip =
                        $"{row.Date:dd/MM/yyyy}\n"
                        +
                        $"{row.Count} hóa đơn\n"
                        +
                        $"{row.Revenue:N0} đ";


                    barArea.Children.Add(
                        bar
                    );
                }


                column.Children.Add(
                    barArea
                );


                TextBlock dateText =
                    new TextBlock
                    {
                        Text =
                            row.Date.ToString(
                                "dd/MM"
                            ),

                        FontSize =
                            8,

                        Foreground =
                            BrushFromHex(
                                "#667085"
                            ),

                        HorizontalAlignment =
                            HorizontalAlignment.Center,

                        Margin =
                            new Thickness(
                                0,
                                7,
                                0,
                                0
                            )
                    };


                column.Children.Add(
                    dateText
                );


                TextBlock countText =
                    new TextBlock
                    {
                        Text =
                            hasMoney
                                ? $"{row.Count} HĐ"
                                : string.Empty,

                        FontSize =
                            7,

                        Foreground =
                            BrushFromHex(
                                "#98A2B3"
                            ),

                        Height =
                            14,

                        HorizontalAlignment =
                            HorizontalAlignment.Center,

                        Margin =
                            new Thickness(
                                0,
                                2,
                                0,
                                0
                            )
                    };


                column.Children.Add(
                    countText
                );


                DailyColumnChartPanel.Children.Add(
                    column
                );
            }
        }


        // =====================================================
        // DAILY TABLE
        // =====================================================

        private void BuildDailyTable(
            List<DailyRevenueRow> dailyRows)
        {
            DailyReportPanel.Children.Clear();


            List<DailyRevenueRow> rows =
                dailyRows
                    .Where(
                        row =>
                            row.Revenue >
                            0
                    )
                    .OrderByDescending(
                        row =>
                            row.Date
                    )
                    .ToList();


            DailyCountTextBlock.Text =
                $"{rows.Count} ngày có doanh thu";


            EmptyReportBorder.Visibility =
                rows.Count ==
                0
                    ? Visibility.Visible
                    : Visibility.Collapsed;


            foreach (DailyRevenueRow row
                     in rows)
            {
                Border border =
                    new Border
                    {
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
                                14,
                                20,
                                14
                            ),

                        Background =
                            Brushes.White
                    };


                border.MouseEnter +=
                    (_, _) =>
                    {
                        border.Background =
                            BrushFromHex(
                                "#F8FAFC"
                            );
                    };


                border.MouseLeave +=
                    (_, _) =>
                    {
                        border.Background =
                            Brushes.White;
                    };


                Grid grid =
                    new Grid();


                grid.ColumnDefinitions.Add(
                    new ColumnDefinition
                    {
                        Width =
                            new GridLength(
                                1.2,
                                GridUnitType.Star
                            )
                    }
                );


                grid.ColumnDefinitions.Add(
                    new ColumnDefinition
                    {
                        Width =
                            new GridLength(
                                1,
                                GridUnitType.Star
                            )
                    }
                );


                grid.ColumnDefinitions.Add(
                    new ColumnDefinition
                    {
                        Width =
                            new GridLength(
                                1,
                                GridUnitType.Star
                            )
                    }
                );


                TextBlock date =
                    CreateCell(
                        row.Date.ToString(
                            "dd/MM/yyyy"
                        ),
                        "#344054",
                        FontWeights.SemiBold
                    );


                TextBlock count =
                    CreateCell(
                        row.Count.ToString(),
                        "#667085",
                        FontWeights.Normal
                    );


                TextBlock revenue =
                    CreateCell(
                        $"{row.Revenue:N0} đ",
                        "#15803D",
                        FontWeights.SemiBold
                    );


                Grid.SetColumn(
                    count,
                    1
                );


                Grid.SetColumn(
                    revenue,
                    2
                );


                grid.Children.Add(
                    date
                );


                grid.Children.Add(
                    count
                );


                grid.Children.Add(
                    revenue
                );


                border.Child =
                    grid;


                DailyReportPanel.Children.Add(
                    border
                );
            }
        }


        // =====================================================
        // PERIOD
        // =====================================================

        private string GetSelectedPeriod()
        {
            if (PeriodComboBox?.SelectedItem
                is ComboBoxItem item)
            {
                return item.Tag
                    ?.ToString()
                    ??
                    "30Days";
            }


            return "30Days";
        }


        private static DateTime? GetStartDate(
            string period,
            DateTime now)
        {
            return period switch
            {
                "Today" =>
                    now.Date,

                "7Days" =>
                    now.Date.AddDays(
                        -6
                    ),

                "30Days" =>
                    now.Date.AddDays(
                        -29
                    ),

                _ =>
                    null
            };
        }


        private void UpdatePeriodDescription(
            string period)
        {
            if (period ==
                "Today")
            {
                PeriodDescriptionTextBlock.Text =
                    "Doanh thu đã thanh toán trong hôm nay.";


                ChartPeriodTextBlock.Text =
                    "Hôm nay";
            }
            else if (period ==
                     "7Days")
            {
                PeriodDescriptionTextBlock.Text =
                    "Xu hướng doanh thu trong 7 ngày gần đây.";


                ChartPeriodTextBlock.Text =
                    "7 ngày";
            }
            else if (period ==
                     "30Days")
            {
                PeriodDescriptionTextBlock.Text =
                    "Xu hướng doanh thu trong 30 ngày gần đây.";


                ChartPeriodTextBlock.Text =
                    "30 ngày";
            }
            else
            {
                PeriodDescriptionTextBlock.Text =
                    "Toàn bộ doanh thu đã ghi nhận.";


                ChartPeriodTextBlock.Text =
                    "Toàn bộ";
            }
        }


        // =====================================================
        // HELPERS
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
                    VerticalAlignment.Center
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


        private static string FormatCompactMoney(
            decimal value)
        {
            if (value >=
                1000000)
            {
                return
                    $"{value / 1000000m:0.#}tr";
            }


            if (value >=
                1000)
            {
                return
                    $"{value / 1000m:0.#}k";
            }


            return value.ToString(
                "N0"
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
                RevenueReportPage_Loaded;


            IsVisibleChanged -=
                RevenueReportPage_IsVisibleChanged;


            ChartScrollViewer.PreviewMouseWheel -=
                ChartScrollViewer_PreviewMouseWheel;


            _db.Dispose();
        }


        // =====================================================
        // MODEL
        // =====================================================

        private sealed class DailyRevenueRow
        {
            public DateTime Date
            {
                get;
                init;
            }


            public int Count
            {
                get;
                init;
            }


            public decimal Revenue
            {
                get;
                init;
            }
        }
    }
}
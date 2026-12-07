using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

using SmartParking.Infrastructure.Data;

namespace SmartParking.DesktopApp
{
    public partial class ParkingMapPage : UserControl, IDisposable
    {
        private readonly SmartParkingDbContext _db;

        private bool _disposed;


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
        // CONSTRUCTOR
        // =====================================================

        public ParkingMapPage()
        {
            InitializeComponent();


            _db =
                new SmartParkingDbContext();


            Loaded +=
                ParkingMapPage_Loaded;
        }


        // =====================================================
        // LOADED
        // =====================================================

        private void ParkingMapPage_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            RefreshData();
        }


        // =====================================================
        // REFRESH
        // =====================================================

        public void RefreshData()
        {
            if (_disposed)
            {
                return;
            }


            try
            {
                _db.ChangeTracker.Clear();


                // =================================================
                // SLOTS
                // =================================================

                var slots =
                    _db.ParkingSlots
                        .ToList()
                        .Where(
                            slot =>
                                IsOperationalSlot(
                                    slot.SlotNumber
                                )
                        )
                        .OrderBy(
                            slot =>
                                slot.ParkingAreaID
                        )
                        .ThenBy(
                            slot =>
                                slot.SlotNumber
                        )
                        .ToList();


                // =================================================
                // ACTIVE SESSIONS
                // =================================================

                var activeSessions =
                    _db.ParkingSessions
                        .Where(
                            session =>
                                session.ExitTime == null
                        )
                        .ToList();


                // =================================================
                // STATISTICS
                // =================================================

                int total =
                    slots.Count;


                int occupied =
                    slots.Count(
                        slot =>
                            activeSessions.Any(
                                session =>
                                    session.ParkingSlot ==
                                    slot.ID
                            )
                    );


                int available =
                    total -
                    occupied;


                TotalMapSlotsTextBlock.Text =
                    total.ToString();


                AvailableMapSlotsTextBlock.Text =
                    available.ToString();


                OccupiedMapSlotsTextBlock.Text =
                    occupied.ToString();


                // =================================================
                // AREA LIST
                // =================================================

                AreaListPanel
                    .Children
                    .Clear();


                var areas =
                    _db.ParkingAreas
                        .Where(
                            area =>
                                area.IsActive
                        )
                        .OrderBy(
                            area =>
                                area.ID
                        )
                        .ToList();


                foreach (var area in areas)
                {
                    var areaSlots =
                        slots
                            .Where(
                                slot =>
                                    slot.ParkingAreaID ==
                                    area.ID
                            )
                            .ToList();


                    if (areaSlots.Count == 0)
                    {
                        continue;
                    }


                    AreaListPanel
                        .Children
                        .Add(
                            CreateAreaCard(
                                area.AreaName,
                                area.Description,
                                areaSlots,
                                activeSessions
                            )
                        );
                }


                ResetSelectedSlot();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Smart Parking",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }


        // =====================================================
        // CREATE AREA CARD
        // =====================================================

        private Border CreateAreaCard(
            string areaName,
            string? description,
            List<ParkingSlot> slots,
            List<ParkingSession> activeSessions)
        {
            int occupied =
                slots.Count(
                    slot =>
                        activeSessions.Any(
                            session =>
                                session.ParkingSlot ==
                                slot.ID
                        )
                );


            int available =
                slots.Count -
                occupied;


            var areaBorder =
                new Border
                {
                    Background =
                        Brushes.White,

                    BorderBrush =
                        new SolidColorBrush(
                            Color.FromRgb(
                                234,
                                236,
                                240
                            )
                        ),

                    BorderThickness =
                        new Thickness(
                            1
                        ),

                    CornerRadius =
                        new CornerRadius(
                            15
                        ),

                    Padding =
                        new Thickness(
                            19
                        ),

                    Margin =
                        new Thickness(
                            0,
                            0,
                            0,
                            16
                        ),

                    Effect =
                        new System.Windows.Media.Effects.DropShadowEffect
                        {
                            Color =
                                Color.FromRgb(
                                    15,
                                    23,
                                    42
                                ),

                            BlurRadius =
                                14,

                            ShadowDepth =
                                2,

                            Opacity =
                                0.04
                        }
                };


            var root =
                new StackPanel();


            // =================================================
            // AREA HEADER
            // =================================================

            var header =
                new Grid
                {
                    Margin =
                        new Thickness(
                            0,
                            0,
                            0,
                            17
                        )
                };


            header.ColumnDefinitions.Add(
                new ColumnDefinition()
            );


            header.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        GridLength.Auto
                }
            );


            // =================================================
            // LEFT HEADER
            // =================================================

            var titleContainer =
                new StackPanel();


            var titleRow =
                new StackPanel
                {
                    Orientation =
                        Orientation.Horizontal
                };


            var areaMarker =
                new Border
                {
                    Width =
                        28,

                    Height =
                        28,

                    CornerRadius =
                        new CornerRadius(
                            8
                        ),

                    Background =
                        new SolidColorBrush(
                            Color.FromRgb(
                                238,
                                242,
                                255
                            )
                        ),

                    Margin =
                        new Thickness(
                            0,
                            0,
                            9,
                            0
                        ),

                    Child =
                        new TextBlock
                        {
                            Text =
                                areaName
                                    .Replace(
                                        "Khu ",
                                        ""
                                    ),

                            FontSize =
                                11,

                            FontWeight =
                                FontWeights.Bold,

                            Foreground =
                                new SolidColorBrush(
                                    Color.FromRgb(
                                        79,
                                        70,
                                        229
                                    )
                                ),

                            HorizontalAlignment =
                                HorizontalAlignment.Center,

                            VerticalAlignment =
                                VerticalAlignment.Center
                        }
                };


            var areaTitle =
                new TextBlock
                {
                    Text =
                        areaName,

                    FontSize =
                        16,

                    FontWeight =
                        FontWeights.SemiBold,

                    Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(
                                17,
                                24,
                                39
                            )
                        ),

                    VerticalAlignment =
                        VerticalAlignment.Center
                };


            titleRow.Children.Add(
                areaMarker
            );


            titleRow.Children.Add(
                areaTitle
            );


            string areaType =
                GetAreaTypeDescription(
                    slots
                );


            string subtitle =
                string.IsNullOrWhiteSpace(
                    description
                )
                    ? areaType
                    : $"{description}  ·  {areaType}";


            var subtitleText =
                new TextBlock
                {
                    Text =
                        subtitle,

                    FontSize =
                        10,

                    Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(
                                148,
                                163,
                                184
                            )
                        ),

                    Margin =
                        new Thickness(
                            37,
                            5,
                            0,
                            0
                        )
                };


            titleContainer.Children.Add(
                titleRow
            );


            titleContainer.Children.Add(
                subtitleText
            );


            // =================================================
            // RIGHT HEADER
            // =================================================

            var rightStats =
                new StackPanel
                {
                    Orientation =
                        Orientation.Horizontal,

                    VerticalAlignment =
                        VerticalAlignment.Center
                };


            var availableBadge =
                CreateSmallBadge(
                    $"{available} trống",
                    Color.FromRgb(
                        236,
                        253,
                        245
                    ),
                    Color.FromRgb(
                        22,
                        101,
                        52
                    )
                );


            availableBadge.Margin =
                new Thickness(
                    0,
                    0,
                    7,
                    0
                );


            var occupiedBadge =
                CreateSmallBadge(
                    $"{occupied} đang dùng",
                    Color.FromRgb(
                        254,
                        242,
                        242
                    ),
                    Color.FromRgb(
                        153,
                        27,
                        27
                    )
                );


            rightStats.Children.Add(
                availableBadge
            );


            rightStats.Children.Add(
                occupiedBadge
            );


            Grid.SetColumn(
                rightStats,
                1
            );


            header.Children.Add(
                titleContainer
            );


            header.Children.Add(
                rightStats
            );


            root.Children.Add(
                header
            );


            // =================================================
            // DIVIDER
            // =================================================

            root.Children.Add(
                new Border
                {
                    Height =
                        1,

                    Background =
                        new SolidColorBrush(
                            Color.FromRgb(
                                243,
                                244,
                                246
                            )
                        ),

                    Margin =
                        new Thickness(
                            0,
                            0,
                            0,
                            16
                        )
                }
            );


            // =================================================
            // SLOT WRAP
            // =================================================

            var slotPanel =
                new WrapPanel();


            foreach (var slot in slots)
            {
                bool isOccupied =
                    activeSessions.Any(
                        session =>
                            session.ParkingSlot ==
                            slot.ID
                    );


                slotPanel
                    .Children
                    .Add(
                        CreateSlotCard(
                            slot,
                            isOccupied
                        )
                    );
            }


            root.Children.Add(
                slotPanel
            );


            areaBorder.Child =
                root;


            return areaBorder;
        }


        // =====================================================
        // SMALL BADGE
        // =====================================================

        private Border CreateSmallBadge(
            string text,
            Color backgroundColor,
            Color foregroundColor)
        {
            return new Border
            {
                Background =
                    new SolidColorBrush(
                        backgroundColor
                    ),

                CornerRadius =
                    new CornerRadius(
                        7
                    ),

                Padding =
                    new Thickness(
                        9,
                        5,
                        9,
                        5
                    ),

                Child =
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
                                foregroundColor
                            )
                    }
            };
        }


        // =====================================================
        // AREA TYPE
        // =====================================================

        private string GetAreaTypeDescription(
            List<ParkingSlot> slots)
        {
            if (slots.Count == 0)
            {
                return "Chưa có vị trí";
            }


            bool hasMotorcycle =
                slots.Any(
                    slot =>
                        slot.VehicleType ==
                        VehicleType.Motorcycle
                );


            bool hasCar =
                slots.Any(
                    slot =>
                        slot.VehicleType ==
                        VehicleType.Car
                );


            if (hasMotorcycle &&
                hasCar)
            {
                return "Xe máy và ô tô";
            }


            if (hasMotorcycle)
            {
                return "Xe máy";
            }


            if (hasCar)
            {
                return "Ô tô";
            }


            return "Bãi đỗ xe";
        }


        // =====================================================
        // CREATE SLOT CARD
        // =====================================================

        private Border CreateSlotCard(
            ParkingSlot slot,
            bool isOccupied)
        {
            Color backgroundColor =
                isOccupied
                    ? Color.FromRgb(
                        255,
                        248,
                        248
                    )
                    : Color.FromRgb(
                        248,
                        253,
                        250
                    );


            Color borderColor =
                isOccupied
                    ? Color.FromRgb(
                        254,
                        202,
                        202
                    )
                    : Color.FromRgb(
                        187,
                        247,
                        208
                    );


            Color statusColor =
                isOccupied
                    ? Color.FromRgb(
                        220,
                        38,
                        38
                    )
                    : Color.FromRgb(
                        22,
                        163,
                        74
                    );


            var card =
                new Border
                {
                    Width =
                        142,

                    Height =
                        110,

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

                    CornerRadius =
                        new CornerRadius(
                            12
                        ),

                    Padding =
                        new Thickness(
                            13
                        ),

                    Margin =
                        new Thickness(
                            0,
                            0,
                            11,
                            11
                        ),

                    Cursor =
                        Cursors.Hand,

                    Tag =
                        slot.ID
                };


            // =================================================
            // HOVER
            // =================================================

            card.MouseEnter +=
                (
                    sender,
                    args
                ) =>
                {
                    card.BorderThickness =
                        new Thickness(
                            1.5
                        );


                    card.RenderTransform =
                        new System.Windows.Media.ScaleTransform(
                            1.02,
                            1.02
                        );


                    card.RenderTransformOrigin =
                        new Point(
                            0.5,
                            0.5
                        );
                };


            card.MouseLeave +=
                (
                    sender,
                    args
                ) =>
                {
                    card.BorderThickness =
                        new Thickness(
                            1
                        );


                    card.RenderTransform =
                        null;
                };


            var root =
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


            // =================================================
            // HEADER
            // =================================================

            var header =
                new Grid();


            header.ColumnDefinitions.Add(
                new ColumnDefinition()
            );


            header.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        GridLength.Auto
                }
            );


            var slotName =
                new TextBlock
                {
                    Text =
                        slot.SlotNumber,

                    FontSize =
                        17,

                    FontWeight =
                        FontWeights.SemiBold,

                    Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(
                                17,
                                24,
                                39
                            )
                        )
                };


            var dot =
                new Border
                {
                    Width =
                        9,

                    Height =
                        9,

                    CornerRadius =
                        new CornerRadius(
                            5
                        ),

                    Background =
                        new SolidColorBrush(
                            statusColor
                        ),

                    VerticalAlignment =
                        VerticalAlignment.Center
                };


            Grid.SetColumn(
                dot,
                1
            );


            header.Children.Add(
                slotName
            );


            header.Children.Add(
                dot
            );


            Grid.SetRow(
                header,
                0
            );


            // =================================================
            // VEHICLE
            // =================================================

            string vehicleTypeText =
                slot.VehicleType ==
                VehicleType.Motorcycle
                    ? "Xe máy"
                    : "Ô tô";


            var vehicle =
                new StackPanel
                {
                    VerticalAlignment =
                        VerticalAlignment.Center
                };


            vehicle.Children.Add(
                new TextBlock
                {
                    Text =
                        vehicleTypeText,

                    FontSize =
                        10,

                    Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(
                                107,
                                114,
                                128
                            )
                        )
                }
            );


            Grid.SetRow(
                vehicle,
                1
            );


            // =================================================
            // STATUS
            // =================================================

            var status =
                new TextBlock
                {
                    Text =
                        isOccupied
                            ? "Đang sử dụng"
                            : "Sẵn sàng",

                    FontSize =
                        9,

                    FontWeight =
                        FontWeights.SemiBold,

                    Foreground =
                        new SolidColorBrush(
                            statusColor
                        )
                };


            Grid.SetRow(
                status,
                2
            );


            root.Children.Add(
                header
            );


            root.Children.Add(
                vehicle
            );


            root.Children.Add(
                status
            );


            card.Child =
                root;


            card.MouseLeftButtonDown +=
                SlotCard_MouseLeftButtonDown;


            return card;
        }


        // =====================================================
        // SLOT CLICK
        // =====================================================

        private void SlotCard_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (sender is not Border border)
            {
                return;
            }


            if (border.Tag is not int slotId)
            {
                return;
            }


            ShowSlotDetails(
                slotId
            );
        }


        // =====================================================
        // SLOT DETAIL
        // =====================================================

        private void ShowSlotDetails(
            int slotId)
        {
            if (_disposed)
            {
                return;
            }


            try
            {
                _db.ChangeTracker.Clear();


                var slot =
                    _db.ParkingSlots
                        .FirstOrDefault(
                            s =>
                                s.ID ==
                                slotId
                        );


                if (slot == null)
                {
                    return;
                }


                var area =
                    _db.ParkingAreas
                        .FirstOrDefault(
                            a =>
                                a.ID ==
                                slot.ParkingAreaID
                        );


                var session =
                    _db.ParkingSessions
                        .Where(
                            s =>
                                s.ParkingSlot ==
                                slot.ID
                                &&
                                s.ExitTime == null
                        )
                        .OrderByDescending(
                            s =>
                                s.EntryTime
                        )
                        .FirstOrDefault();


                var vehicle =
                    session == null
                        ? null
                        : _db.Vehicles
                            .FirstOrDefault(
                                v =>
                                    v.ID ==
                                    session.VehicleID
                            );


                bool isOccupied =
                    session != null;


                // =================================================
                // SHOW DETAIL
                // =================================================

                SlotDetailEmptyPanel.Visibility =
                    Visibility.Collapsed;


                SlotDetailPanel.Visibility =
                    Visibility.Visible;


                DetailSlotTextBlock.Text =
                    slot.SlotNumber;


                DetailAreaTextBlock.Text =
                    area?.AreaName
                    ?? GetFallbackAreaName(
                        slot.ParkingAreaID
                    );


                DetailVehicleTypeTextBlock.Text =
                    slot.VehicleType ==
                    VehicleType.Motorcycle
                        ? "Xe máy"
                        : "Ô tô";


                // =================================================
                // OCCUPIED
                // =================================================

                if (isOccupied)
                {
                    DetailStatusBadge.Background =
                        new SolidColorBrush(
                            Color.FromRgb(
                                254,
                                242,
                                242
                            )
                        );


                    DetailStatusTextBlock.Text =
                        "Đang sử dụng";


                    DetailStatusTextBlock.Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(
                                220,
                                38,
                                38
                            )
                        );


                    OccupiedVehicleDetailPanel.Visibility =
                        Visibility.Visible;


                    AvailableSlotInfoBorder.Visibility =
                        Visibility.Collapsed;


                    DetailLicensePlateTextBlock.Text =
                        vehicle?.LicensePlate
                        ?? "--";


                    DetailEntryTimeTextBlock.Text =
                        session!.EntryTime.ToString(
                            "dd/MM/yyyy HH:mm:ss"
                        );
                }

                // =================================================
                // AVAILABLE
                // =================================================

                else
                {
                    DetailStatusBadge.Background =
                        new SolidColorBrush(
                            Color.FromRgb(
                                236,
                                253,
                                245
                            )
                        );


                    DetailStatusTextBlock.Text =
                        "Trống";


                    DetailStatusTextBlock.Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(
                                22,
                                163,
                                74
                            )
                        );


                    OccupiedVehicleDetailPanel.Visibility =
                        Visibility.Collapsed;


                    AvailableSlotInfoBorder.Visibility =
                        Visibility.Visible;


                    DetailLicensePlateTextBlock.Text =
                        "--";


                    DetailEntryTimeTextBlock.Text =
                        "--";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Smart Parking",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }


        // =====================================================
        // FALLBACK AREA
        // =====================================================

        private string GetFallbackAreaName(
            int areaId)
        {
            if (areaId == 1)
            {
                return "Khu A";
            }


            if (areaId == 2)
            {
                return "Khu B";
            }


            return $"Khu {areaId}";
        }


        // =====================================================
        // OPERATIONAL SLOT
        // =====================================================

        private static bool IsOperationalSlot(
            string slotNumber)
        {
            return OperationalSlotNumbers.Contains(
                slotNumber,
                StringComparer.OrdinalIgnoreCase
            );
        }


        // =====================================================
        // RESET DETAIL
        // =====================================================

        private void ResetSelectedSlot()
        {
            SlotDetailEmptyPanel.Visibility =
                Visibility.Visible;


            SlotDetailPanel.Visibility =
                Visibility.Collapsed;
        }


        // =====================================================
        // REFRESH BUTTON
        // =====================================================

        private void RefreshButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            RefreshData();
        }


        // =====================================================
        // DISPOSE
        // =====================================================

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }


            _disposed =
                true;


            Loaded -=
                ParkingMapPage_Loaded;


            _db.Dispose();
        }
    }
}
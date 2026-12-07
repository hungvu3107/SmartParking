using System;
using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

using MQTTnet;

namespace SmartParking.IotSimulator
{
    public partial class MainWindow : Window
    {
        // =====================================================
        // MQTT CONFIG
        // =====================================================

        private const string BrokerHost =
            "broker.hivemq.com";


        private const int BrokerPort =
            1883;


        private const string EntryRequestTopic =
            "smartparking/gate/entry/request";


        private const string EntryResultTopic =
            "smartparking/gate/entry/result";


        private const string ExitRequestTopic =
            "smartparking/gate/exit/request";


        private const string ExitResultTopic =
            "smartparking/gate/exit/result";


        private const int ResponseTimeoutSeconds =
            10;


        // =====================================================
        // MQTT
        // =====================================================

        private readonly IMqttClient _mqttClient;


        private readonly string _clientId;


        private bool _isConnecting;


        private bool _isClosing;


        // =====================================================
        // REQUEST STATE
        // =====================================================

        private bool _isWaitingEntryResult;


        private bool _isWaitingExitResult;


        private string? _pendingEntryRequestId;


        private string? _pendingExitRequestId;


        private CancellationTokenSource? _entryTimeoutCts;


        private CancellationTokenSource? _exitTimeoutCts;


        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public MainWindow()
        {
            InitializeComponent();


            _clientId =
                "SmartParking-IotSimulator-"
                +
                Guid.NewGuid()
                    .ToString(
                        "N"
                    );


            MqttClientFactory factory =
                new MqttClientFactory();


            _mqttClient =
                factory.CreateMqttClient();


            _mqttClient.ConnectedAsync +=
                MqttClient_ConnectedAsync;


            _mqttClient.DisconnectedAsync +=
                MqttClient_DisconnectedAsync;


            _mqttClient.ApplicationMessageReceivedAsync +=
                MqttClient_ApplicationMessageReceivedAsync;
        }


        // =====================================================
        // WINDOW
        // =====================================================

        private async void Window_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            ResetEntryResult();

            ResetExitResult();


            await ConnectMqttAsync();
        }


        private void MinimizeButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            WindowState =
                WindowState.Minimized;
        }


        private void CloseButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }


        private void TitleBar_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (e.ChangedButton !=
                MouseButton.Left)
            {
                return;
            }


            if (e.ButtonState !=
                MouseButtonState.Pressed)
            {
                return;
            }


            try
            {
                DragMove();
            }
            catch
            {
            }
        }


        // =====================================================
        // CONNECT MQTT
        // =====================================================

        private async Task ConnectMqttAsync()
        {
            if (_isClosing ||
                _isConnecting)
            {
                return;
            }


            if (_mqttClient.IsConnected)
            {
                SetConnectedState();

                return;
            }


            _isConnecting =
                true;


            ReconnectButton.IsEnabled =
                false;


            ConnectionStatusDot.Fill =
                Brushes.Orange;


            ConnectionStatusTextBlock.Text =
                "Đang kết nối...";


            AddLog(
                "SYSTEM",
                $"Connecting to {BrokerHost}:{BrokerPort}"
            );


            try
            {
                var options =
                    new MqttClientOptionsBuilder()
                        .WithClientId(
                            _clientId
                        )
                        .WithTcpServer(
                            BrokerHost,
                            BrokerPort
                        )
                        .Build();


                await _mqttClient.ConnectAsync(
                    options,
                    CancellationToken.None
                );


                await SubscribeToResultTopicsAsync();


                AddLog(
                    "SYSTEM",
                    "Subscribed entry/result và exit/result"
                );
            }
            catch (Exception ex)
            {
                SetDisconnectedState();


                AddLog(
                    "ERROR",
                    ex.Message
                );


                MessageBox.Show(
                    "Không thể kết nối MQTT broker.\n\n"
                    +
                    ex.Message,
                    "IoT Simulator",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
            finally
            {
                _isConnecting =
                    false;


                if (!_isClosing)
                {
                    ReconnectButton.IsEnabled =
                        true;
                }
            }
        }


        // =====================================================
        // SUBSCRIBE RESULTS
        // =====================================================

        private async Task SubscribeToResultTopicsAsync()
        {
            var options =
                new MqttClientSubscribeOptionsBuilder()
                    .WithTopicFilter(
                        EntryResultTopic
                    )
                    .WithTopicFilter(
                        ExitResultTopic
                    )
                    .Build();


            await _mqttClient.SubscribeAsync(
                options,
                CancellationToken.None
            );
        }


        // =====================================================
        // CONNECTED
        // =====================================================

        private Task MqttClient_ConnectedAsync(
            MqttClientConnectedEventArgs args)
        {
            if (_isClosing)
            {
                return Task.CompletedTask;
            }


            Dispatcher.BeginInvoke(
                new Action(
                    () =>
                    {
                        if (_isClosing)
                        {
                            return;
                        }


                        SetConnectedState();


                        AddLog(
                            "SYSTEM",
                            "MQTT connected"
                        );
                    }
                )
            );


            return Task.CompletedTask;
        }


        // =====================================================
        // DISCONNECTED
        // =====================================================

        private Task MqttClient_DisconnectedAsync(
            MqttClientDisconnectedEventArgs args)
        {
            if (_isClosing)
            {
                return Task.CompletedTask;
            }


            Dispatcher.BeginInvoke(
                new Action(
                    () =>
                    {
                        if (_isClosing)
                        {
                            return;
                        }


                        SetDisconnectedState();


                        AddLog(
                            "SYSTEM",
                            "MQTT disconnected"
                        );
                    }
                )
            );


            return Task.CompletedTask;
        }


        // =====================================================
        // RECEIVE RESULT
        // =====================================================

        private Task MqttClient_ApplicationMessageReceivedAsync(
            MqttApplicationMessageReceivedEventArgs args)
        {
            if (_isClosing)
            {
                return Task.CompletedTask;
            }


            string topic =
                args.ApplicationMessage.Topic;


            string payload =
                Encoding.UTF8.GetString(
                    args.ApplicationMessage.Payload
                        .ToArray()
                );


            Dispatcher.BeginInvoke(
                new Action(
                    () =>
                    {
                        if (_isClosing)
                        {
                            return;
                        }


                        AddLog(
                            "RECV",
                            $"{topic} | {payload}"
                        );


                        string? responseRequestId =
                            GetRequestId(
                                payload
                            );


                        // =====================================
                        // ENTRY RESULT
                        // =====================================

                        if (topic ==
                            EntryResultTopic)
                        {
                            if (!_isWaitingEntryResult)
                            {
                                AddLog(
                                    "IGNORE",
                                    "Entry response thừa/cũ."
                                );

                                return;
                            }


                            if (string.IsNullOrWhiteSpace(
                                    responseRequestId
                                ))
                            {
                                AddLog(
                                    "IGNORE",
                                    "Entry response không có requestId."
                                );

                                return;
                            }


                            if (!string.Equals(
                                    responseRequestId,
                                    _pendingEntryRequestId,
                                    StringComparison.Ordinal
                                ))
                            {
                                AddLog(
                                    "IGNORE",
                                    "Entry response thuộc request khác."
                                );

                                return;
                            }


                            FinishEntryRequest();


                            HandleEntryResult(
                                payload
                            );


                            return;
                        }


                        // =====================================
                        // EXIT RESULT
                        // =====================================

                        if (topic ==
                            ExitResultTopic)
                        {
                            if (!_isWaitingExitResult)
                            {
                                AddLog(
                                    "IGNORE",
                                    "Exit response thừa/cũ."
                                );

                                return;
                            }


                            if (string.IsNullOrWhiteSpace(
                                    responseRequestId
                                ))
                            {
                                AddLog(
                                    "IGNORE",
                                    "Exit response không có requestId."
                                );

                                return;
                            }


                            if (!string.Equals(
                                    responseRequestId,
                                    _pendingExitRequestId,
                                    StringComparison.Ordinal
                                ))
                            {
                                AddLog(
                                    "IGNORE",
                                    "Exit response thuộc request khác."
                                );

                                return;
                            }


                            FinishExitRequest();


                            HandleExitResult(
                                payload
                            );
                        }
                    }
                )
            );


            return Task.CompletedTask;
        }


        // =====================================================
        // ENTRY BUTTON
        // =====================================================

        private async void EntryButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isWaitingEntryResult)
            {
                return;
            }


            string licensePlate =
                NormalizeLicensePlate(
                    EntryLicensePlateTextBox.Text
                );


            if (string.IsNullOrWhiteSpace(
                    licensePlate
                ))
            {
                MessageBox.Show(
                    "Vui lòng nhập biển số xe.",
                    "IoT Simulator",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );


                EntryLicensePlateTextBox.Focus();

                return;
            }


            if (!await EnsureConnectedAsync())
            {
                return;
            }


            string vehicleType =
                EntryVehicleTypeComboBox.SelectedIndex ==
                1
                    ? "Car"
                    : "Motorcycle";


            string requestId =
                Guid.NewGuid()
                    .ToString(
                        "N"
                    );


            _pendingEntryRequestId =
                requestId;


            EntryRequest request =
                new EntryRequest
                {
                    RequestId =
                        requestId,

                    LicensePlate =
                        licensePlate,

                    VehicleType =
                        vehicleType
                };


            string payload =
                JsonSerializer.Serialize(
                    request
                );


            _isWaitingEntryResult =
                true;


            EntryButton.IsEnabled =
                false;


            SetEntryWaitingState();


            StartEntryResponseTimeout();


            try
            {
                await PublishAsync(
                    EntryRequestTopic,
                    payload
                );


                AddLog(
                    "SEND",
                    $"{EntryRequestTopic} | {payload}"
                );


                if (string.IsNullOrWhiteSpace(
                        ExitLicensePlateTextBox.Text
                    ))
                {
                    ExitLicensePlateTextBox.Text =
                        licensePlate;
                }
            }
            catch (Exception ex)
            {
                FinishEntryRequest();


                ShowEntryError(
                    "Không gửi được yêu cầu: "
                    +
                    ex.Message
                );


                AddLog(
                    "ERROR",
                    ex.Message
                );
            }
        }


        // =====================================================
        // EXIT BUTTON
        // =====================================================

        private async void ExitButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isWaitingExitResult)
            {
                return;
            }


            string licensePlate =
                NormalizeLicensePlate(
                    ExitLicensePlateTextBox.Text
                );


            if (string.IsNullOrWhiteSpace(
                    licensePlate
                ))
            {
                MessageBox.Show(
                    "Vui lòng nhập biển số xe.",
                    "IoT Simulator",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );


                ExitLicensePlateTextBox.Focus();

                return;
            }


            if (!await EnsureConnectedAsync())
            {
                return;
            }


            string requestId =
                Guid.NewGuid()
                    .ToString(
                        "N"
                    );


            _pendingExitRequestId =
                requestId;


            ExitRequest request =
                new ExitRequest
                {
                    RequestId =
                        requestId,

                    LicensePlate =
                        licensePlate
                };


            string payload =
                JsonSerializer.Serialize(
                    request
                );


            _isWaitingExitResult =
                true;


            ExitButton.IsEnabled =
                false;


            SetExitWaitingState();


            StartExitResponseTimeout();


            try
            {
                await PublishAsync(
                    ExitRequestTopic,
                    payload
                );


                AddLog(
                    "SEND",
                    $"{ExitRequestTopic} | {payload}"
                );
            }
            catch (Exception ex)
            {
                FinishExitRequest();


                ShowExitError(
                    "Không gửi được yêu cầu: "
                    +
                    ex.Message
                );


                AddLog(
                    "ERROR",
                    ex.Message
                );
            }
        }


        // =====================================================
        // ENTRY TIMEOUT
        // =====================================================

        private void StartEntryResponseTimeout()
        {
            _entryTimeoutCts?.Cancel();

            _entryTimeoutCts?.Dispose();


            _entryTimeoutCts =
                new CancellationTokenSource();


            CancellationToken token =
                _entryTimeoutCts.Token;


            _ =
                Task.Run(
                    async () =>
                    {
                        try
                        {
                            await Task.Delay(
                                TimeSpan.FromSeconds(
                                    ResponseTimeoutSeconds
                                ),
                                token
                            );


                            if (token.IsCancellationRequested)
                            {
                                return;
                            }


                            await Dispatcher.InvokeAsync(
                                () =>
                                {
                                    if (!_isWaitingEntryResult)
                                    {
                                        return;
                                    }


                                    FinishEntryRequest();


                                    ShowEntryError(
                                        "Hết thời gian chờ phản hồi từ SmartParking."
                                    );


                                    AddLog(
                                        "ERROR",
                                        "Entry response timeout"
                                    );
                                }
                            );
                        }
                        catch (OperationCanceledException)
                        {
                        }
                    }
                );
        }


        // =====================================================
        // EXIT TIMEOUT
        // =====================================================

        private void StartExitResponseTimeout()
        {
            _exitTimeoutCts?.Cancel();

            _exitTimeoutCts?.Dispose();


            _exitTimeoutCts =
                new CancellationTokenSource();


            CancellationToken token =
                _exitTimeoutCts.Token;


            _ =
                Task.Run(
                    async () =>
                    {
                        try
                        {
                            await Task.Delay(
                                TimeSpan.FromSeconds(
                                    ResponseTimeoutSeconds
                                ),
                                token
                            );


                            if (token.IsCancellationRequested)
                            {
                                return;
                            }


                            await Dispatcher.InvokeAsync(
                                () =>
                                {
                                    if (!_isWaitingExitResult)
                                    {
                                        return;
                                    }


                                    FinishExitRequest();


                                    ShowExitError(
                                        "Hết thời gian chờ phản hồi từ SmartParking."
                                    );


                                    AddLog(
                                        "ERROR",
                                        "Exit response timeout"
                                    );
                                }
                            );
                        }
                        catch (OperationCanceledException)
                        {
                        }
                    }
                );
        }


        // =====================================================
        // FINISH ENTRY
        // =====================================================

        private void FinishEntryRequest()
        {
            _entryTimeoutCts?.Cancel();

            _entryTimeoutCts?.Dispose();

            _entryTimeoutCts =
                null;


            _isWaitingEntryResult =
                false;


            _pendingEntryRequestId =
                null;


            if (!_isClosing)
            {
                EntryButton.IsEnabled =
                    true;
            }
        }


        // =====================================================
        // FINISH EXIT
        // =====================================================

        private void FinishExitRequest()
        {
            _exitTimeoutCts?.Cancel();

            _exitTimeoutCts?.Dispose();

            _exitTimeoutCts =
                null;


            _isWaitingExitResult =
                false;


            _pendingExitRequestId =
                null;


            if (!_isClosing)
            {
                ExitButton.IsEnabled =
                    true;
            }
        }


        // =====================================================
        // GET REQUEST ID
        // =====================================================

        private static string? GetRequestId(
            string payload)
        {
            if (string.IsNullOrWhiteSpace(
                    payload
                ))
            {
                return null;
            }


            try
            {
                using JsonDocument document =
                    JsonDocument.Parse(
                        payload
                    );


                if (!document.RootElement.TryGetProperty(
                        "requestId",
                        out JsonElement element
                    ))
                {
                    return null;
                }


                if (element.ValueKind !=
                    JsonValueKind.String)
                {
                    return null;
                }


                string? requestId =
                    element.GetString();


                return string.IsNullOrWhiteSpace(
                    requestId
                )
                    ? null
                    : requestId;
            }
            catch
            {
                return null;
            }
        }


        // =====================================================
        // PUBLISH
        // =====================================================

        private async Task PublishAsync(
            string topic,
            string payload)
        {
            var message =
                new MqttApplicationMessageBuilder()
                    .WithTopic(
                        topic
                    )
                    .WithPayload(
                        payload
                    )
                    .Build();


            await _mqttClient.PublishAsync(
                message,
                CancellationToken.None
            );
        }


        // =====================================================
        // CONNECTION
        // =====================================================

        private async Task<bool> EnsureConnectedAsync()
        {
            if (_mqttClient.IsConnected)
            {
                return true;
            }


            await ConnectMqttAsync();


            if (_mqttClient.IsConnected)
            {
                return true;
            }


            MessageBox.Show(
                "IoT Simulator chưa kết nối được MQTT broker.",
                "IoT Simulator",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );


            return false;
        }


        // =====================================================
        // HANDLE ENTRY RESULT
        // =====================================================

        private void HandleEntryResult(
            string payload)
        {
            try
            {
                EntryResult? result =
                    JsonSerializer.Deserialize<EntryResult>(
                        payload
                    );


                if (result ==
                    null)
                {
                    ShowEntryError(
                        "Không đọc được phản hồi từ hệ thống."
                    );

                    return;
                }


                if (!result.Success)
                {
                    ShowEntryError(
                        result.Message
                        ??
                        "Yêu cầu xe vào thất bại."
                    );

                    return;
                }


                EntryResultPlaceholderTextBlock.Visibility =
                    Visibility.Collapsed;


                EntryResultContentPanel.Visibility =
                    Visibility.Visible;


                EntryResultPlateTextBlock.Text =
                    EmptyToDash(
                        result.LicensePlate
                    );


                EntryResultVehicleTypeTextBlock.Text =
                    GetVehicleTypeDisplayName(
                        result.VehicleType
                    );


                EntryResultSlotTextBlock.Text =
                    EmptyToDash(
                        result.Slot
                    );


                EntryResultTimeTextBlock.Text =
                    FormatDateTime(
                        result.EntryTime
                    );


                EntryResultMessageTextBlock.Text =
                    result.Message
                    ??
                    string.Empty;


                EntryStatusBadge.Background =
                    BrushFromHex(
                        "#DCFCE7"
                    );


                EntryStatusTextBlock.Text =
                    "THÀNH CÔNG";


                EntryStatusTextBlock.Foreground =
                    BrushFromHex(
                        "#15803D"
                    );


                EntryBarrierTextBlock.Text =
                    "MỞ";


                EntryBarrierTextBlock.Foreground =
                    BrushFromHex(
                        "#15803D"
                    );
            }
            catch
            {
                ShowEntryError(
                    "Không đọc được phản hồi xe vào."
                );
            }
        }


        // =====================================================
        // HANDLE EXIT RESULT
        // =====================================================

        private void HandleExitResult(
            string payload)
        {
            try
            {
                ExitResult? result =
                    JsonSerializer.Deserialize<ExitResult>(
                        payload
                    );


                if (result ==
                    null)
                {
                    ShowExitError(
                        "Không đọc được phản hồi từ hệ thống."
                    );

                    return;
                }


                if (!result.Success)
                {
                    ShowExitError(
                        result.Message
                        ??
                        "Yêu cầu xe ra thất bại."
                    );

                    return;
                }


                ExitResultPlaceholderTextBlock.Visibility =
                    Visibility.Collapsed;


                ExitResultContentPanel.Visibility =
                    Visibility.Visible;


                ExitResultPlateTextBlock.Text =
                    EmptyToDash(
                        result.LicensePlate
                    );


                ExitResultVehicleTypeTextBlock.Text =
                    GetVehicleTypeDisplayName(
                        result.VehicleType
                    );


                ExitResultSlotTextBlock.Text =
                    EmptyToDash(
                        result.Slot
                    );


                ExitResultFeeTextBlock.Text =
                    result.Fee.HasValue
                        ? $"{result.Fee.Value:N0} đ"
                        : "-";


                ExitPaymentStatusTextBlock.Text =
                    GetPaymentStatusDisplayName(
                        result.PaymentStatus
                    );


                ExitResultTimeTextBlock.Text =
                    FormatDateTime(
                        result.ExitTime
                    );


                ExitResultMessageTextBlock.Text =
                    result.Message
                    ??
                    string.Empty;


                ExitStatusBadge.Background =
                    BrushFromHex(
                        "#DCFCE7"
                    );


                ExitStatusTextBlock.Text =
                    "THÀNH CÔNG";


                ExitStatusTextBlock.Foreground =
                    BrushFromHex(
                        "#15803D"
                    );


                ExitBarrierTextBlock.Text =
                    "MỞ";


                ExitBarrierTextBlock.Foreground =
                    BrushFromHex(
                        "#15803D"
                    );
            }
            catch
            {
                ShowExitError(
                    "Không đọc được phản hồi xe ra."
                );
            }
        }


        // =====================================================
        // ENTRY RESET
        // =====================================================

        private void ResetEntryResult()
        {
            EntryResultContentPanel.Visibility =
                Visibility.Collapsed;


            EntryResultPlaceholderTextBlock.Visibility =
                Visibility.Visible;


            EntryResultPlaceholderTextBlock.Text =
                "Chưa gửi yêu cầu.";


            EntryResultPlaceholderTextBlock.Foreground =
                BrushFromHex(
                    "#64748B"
                );


            EntryStatusBadge.Background =
                BrushFromHex(
                    "#F1F5F9"
                );


            EntryStatusTextBlock.Text =
                "CHỜ";


            EntryStatusTextBlock.Foreground =
                BrushFromHex(
                    "#64748B"
                );


            EntryBarrierTextBlock.Text =
                "ĐÓNG";


            EntryBarrierTextBlock.Foreground =
                BrushFromHex(
                    "#475569"
                );
        }


        // =====================================================
        // ENTRY WAITING
        // =====================================================

        private void SetEntryWaitingState()
        {
            EntryResultContentPanel.Visibility =
                Visibility.Collapsed;


            EntryResultPlaceholderTextBlock.Visibility =
                Visibility.Visible;


            EntryResultPlaceholderTextBlock.Text =
                "Đang chờ phản hồi từ SmartParking...";


            EntryResultPlaceholderTextBlock.Foreground =
                BrushFromHex(
                    "#475569"
                );


            EntryStatusBadge.Background =
                BrushFromHex(
                    "#FEF3C7"
                );


            EntryStatusTextBlock.Text =
                "ĐANG XỬ LÝ";


            EntryStatusTextBlock.Foreground =
                BrushFromHex(
                    "#B45309"
                );


            EntryBarrierTextBlock.Text =
                "ĐÓNG";


            EntryBarrierTextBlock.Foreground =
                BrushFromHex(
                    "#475569"
                );
        }


        // =====================================================
        // ENTRY ERROR
        // =====================================================

        private void ShowEntryError(
            string message)
        {
            EntryResultContentPanel.Visibility =
                Visibility.Collapsed;


            EntryResultPlaceholderTextBlock.Visibility =
                Visibility.Visible;


            EntryResultPlaceholderTextBlock.Text =
                message;


            EntryResultPlaceholderTextBlock.Foreground =
                BrushFromHex(
                    "#B91C1C"
                );


            EntryStatusBadge.Background =
                BrushFromHex(
                    "#FEE2E2"
                );


            EntryStatusTextBlock.Text =
                "TỪ CHỐI";


            EntryStatusTextBlock.Foreground =
                BrushFromHex(
                    "#B91C1C"
                );


            EntryBarrierTextBlock.Text =
                "ĐÓNG";


            EntryBarrierTextBlock.Foreground =
                BrushFromHex(
                    "#B91C1C"
                );
        }


        // =====================================================
        // EXIT RESET
        // =====================================================

        private void ResetExitResult()
        {
            ExitResultContentPanel.Visibility =
                Visibility.Collapsed;


            ExitResultPlaceholderTextBlock.Visibility =
                Visibility.Visible;


            ExitResultPlaceholderTextBlock.Text =
                "Chưa gửi yêu cầu.";


            ExitResultPlaceholderTextBlock.Foreground =
                BrushFromHex(
                    "#64748B"
                );


            ExitStatusBadge.Background =
                BrushFromHex(
                    "#F1F5F9"
                );


            ExitStatusTextBlock.Text =
                "CHỜ";


            ExitStatusTextBlock.Foreground =
                BrushFromHex(
                    "#64748B"
                );


            ExitBarrierTextBlock.Text =
                "ĐÓNG";


            ExitBarrierTextBlock.Foreground =
                BrushFromHex(
                    "#475569"
                );
        }


        // =====================================================
        // EXIT WAITING
        // =====================================================

        private void SetExitWaitingState()
        {
            ExitResultContentPanel.Visibility =
                Visibility.Collapsed;


            ExitResultPlaceholderTextBlock.Visibility =
                Visibility.Visible;


            ExitResultPlaceholderTextBlock.Text =
                "Đang chờ phản hồi từ SmartParking...";


            ExitResultPlaceholderTextBlock.Foreground =
                BrushFromHex(
                    "#475569"
                );


            ExitStatusBadge.Background =
                BrushFromHex(
                    "#FEF3C7"
                );


            ExitStatusTextBlock.Text =
                "ĐANG XỬ LÝ";


            ExitStatusTextBlock.Foreground =
                BrushFromHex(
                    "#B45309"
                );


            ExitBarrierTextBlock.Text =
                "ĐÓNG";


            ExitBarrierTextBlock.Foreground =
                BrushFromHex(
                    "#475569"
                );
        }


        // =====================================================
        // EXIT ERROR
        // =====================================================

        private void ShowExitError(
            string message)
        {
            ExitResultContentPanel.Visibility =
                Visibility.Collapsed;


            ExitResultPlaceholderTextBlock.Visibility =
                Visibility.Visible;


            ExitResultPlaceholderTextBlock.Text =
                message;


            ExitResultPlaceholderTextBlock.Foreground =
                BrushFromHex(
                    "#B91C1C"
                );


            ExitStatusBadge.Background =
                BrushFromHex(
                    "#FEE2E2"
                );


            ExitStatusTextBlock.Text =
                "TỪ CHỐI";


            ExitStatusTextBlock.Foreground =
                BrushFromHex(
                    "#B91C1C"
                );


            ExitBarrierTextBlock.Text =
                "ĐÓNG";


            ExitBarrierTextBlock.Foreground =
                BrushFromHex(
                    "#B91C1C"
                );
        }


        // =====================================================
        // RECONNECT
        // =====================================================

        private async void ReconnectButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isClosing)
            {
                return;
            }


            try
            {
                if (_mqttClient.IsConnected)
                {
                    await _mqttClient.DisconnectAsync();
                }
            }
            catch (Exception ex)
            {
                AddLog(
                    "ERROR",
                    ex.Message
                );
            }


            await ConnectMqttAsync();
        }


        // =====================================================
        // CLEAR LOG
        // =====================================================

        private void ClearLogButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LogListBox.Items.Clear();
        }


        // =====================================================
        // CONNECTION UI
        // =====================================================

        private void SetConnectedState()
        {
            ConnectionStatusDot.Fill =
                Brushes.LimeGreen;


            ConnectionStatusTextBlock.Text =
                "MQTT Connected";
        }


        private void SetDisconnectedState()
        {
            ConnectionStatusDot.Fill =
                Brushes.Red;


            ConnectionStatusTextBlock.Text =
                "MQTT Disconnected";
        }


        // =====================================================
        // LOG
        // =====================================================

        private void AddLog(
            string direction,
            string message)
        {
            string line =
                $"{DateTime.Now:HH:mm:ss}  "
                +
                $"{direction,-7} "
                +
                message;


            LogListBox.Items.Insert(
                0,
                line
            );


            while (LogListBox.Items.Count >
                   200)
            {
                LogListBox.Items.RemoveAt(
                    LogListBox.Items.Count -
                    1
                );
            }
        }


        // =====================================================
        // HELPERS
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


        private static string GetVehicleTypeDisplayName(
            string? vehicleType)
        {
            if (string.Equals(
                    vehicleType,
                    "Car",
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                return "Ô tô";
            }


            if (string.Equals(
                    vehicleType,
                    "Motorcycle",
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                return "Xe máy";
            }


            return EmptyToDash(
                vehicleType
            );
        }


        private static string GetPaymentStatusDisplayName(
            string? status)
        {
            if (string.Equals(
                    status,
                    "Pending",
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                return "Chờ thanh toán";
            }


            if (string.Equals(
                    status,
                    "Paid",
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                return "Đã thanh toán";
            }


            if (string.Equals(
                    status,
                    "Cancelled",
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                return "Đã hủy";
            }


            return EmptyToDash(
                status
            );
        }


        private static string FormatDateTime(
            string? value)
        {
            if (string.IsNullOrWhiteSpace(
                    value
                ))
            {
                return "-";
            }


            if (DateTimeOffset.TryParse(
                    value,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTimeOffset dateTime
                ))
            {
                return dateTime.ToString(
                    "dd/MM/yyyy HH:mm:ss"
                );
            }


            return value;
        }


        private static string EmptyToDash(
            string? value)
        {
            return string.IsNullOrWhiteSpace(
                value
            )
                ? "-"
                : value;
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
        // CLOSE
        // =====================================================

        protected override void OnClosed(
            EventArgs e)
        {
            _isClosing =
                true;


            try
            {
                _entryTimeoutCts?.Cancel();

                _entryTimeoutCts?.Dispose();

                _entryTimeoutCts =
                    null;


                _exitTimeoutCts?.Cancel();

                _exitTimeoutCts?.Dispose();

                _exitTimeoutCts =
                    null;
            }
            catch
            {
            }


            try
            {
                _mqttClient.ConnectedAsync -=
                    MqttClient_ConnectedAsync;


                _mqttClient.DisconnectedAsync -=
                    MqttClient_DisconnectedAsync;


                _mqttClient.ApplicationMessageReceivedAsync -=
                    MqttClient_ApplicationMessageReceivedAsync;
            }
            catch
            {
            }


            try
            {
                if (_mqttClient.IsConnected)
                {
                    _mqttClient
                        .DisconnectAsync()
                        .GetAwaiter()
                        .GetResult();
                }
            }
            catch
            {
            }


            try
            {
                _mqttClient.Dispose();
            }
            catch
            {
            }


            base.OnClosed(
                e
            );
        }


        // =====================================================
        // ENTRY REQUEST
        // =====================================================

        private sealed class EntryRequest
        {
            [JsonPropertyName("requestId")]
            public string RequestId
            {
                get;
                set;
            } = string.Empty;


            [JsonPropertyName("licensePlate")]
            public string LicensePlate
            {
                get;
                set;
            } = string.Empty;


            [JsonPropertyName("vehicleType")]
            public string VehicleType
            {
                get;
                set;
            } = string.Empty;
        }


        // =====================================================
        // EXIT REQUEST
        // =====================================================

        private sealed class ExitRequest
        {
            [JsonPropertyName("requestId")]
            public string RequestId
            {
                get;
                set;
            } = string.Empty;


            [JsonPropertyName("licensePlate")]
            public string LicensePlate
            {
                get;
                set;
            } = string.Empty;
        }


        // =====================================================
        // ENTRY RESULT
        // =====================================================

        private sealed class EntryResult
        {
            [JsonPropertyName("requestId")]
            public string? RequestId
            {
                get;
                set;
            }


            [JsonPropertyName("success")]
            public bool Success
            {
                get;
                set;
            }


            [JsonPropertyName("licensePlate")]
            public string? LicensePlate
            {
                get;
                set;
            }


            [JsonPropertyName("vehicleType")]
            public string? VehicleType
            {
                get;
                set;
            }


            [JsonPropertyName("slot")]
            public string? Slot
            {
                get;
                set;
            }


            [JsonPropertyName("sessionId")]
            public int? SessionId
            {
                get;
                set;
            }


            [JsonPropertyName("entryTime")]
            public string? EntryTime
            {
                get;
                set;
            }


            [JsonPropertyName("message")]
            public string? Message
            {
                get;
                set;
            }
        }


        // =====================================================
        // EXIT RESULT
        // =====================================================

        private sealed class ExitResult
        {
            [JsonPropertyName("requestId")]
            public string? RequestId
            {
                get;
                set;
            }


            [JsonPropertyName("success")]
            public bool Success
            {
                get;
                set;
            }


            [JsonPropertyName("licensePlate")]
            public string? LicensePlate
            {
                get;
                set;
            }


            [JsonPropertyName("vehicleType")]
            public string? VehicleType
            {
                get;
                set;
            }


            [JsonPropertyName("slot")]
            public string? Slot
            {
                get;
                set;
            }


            [JsonPropertyName("sessionId")]
            public int? SessionId
            {
                get;
                set;
            }


            [JsonPropertyName("entryTime")]
            public string? EntryTime
            {
                get;
                set;
            }


            [JsonPropertyName("exitTime")]
            public string? ExitTime
            {
                get;
                set;
            }


            [JsonPropertyName("fee")]
            public decimal? Fee
            {
                get;
                set;
            }


            [JsonPropertyName("paymentStatus")]
            public string? PaymentStatus
            {
                get;
                set;
            }


            [JsonPropertyName("message")]
            public string? Message
            {
                get;
                set;
            }
        }
    }
}
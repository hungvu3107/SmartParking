using System;
using System.Threading;
using System.Threading.Tasks;

using MQTTnet;
using MQTTnet.Protocol;

namespace SmartParking.DesktopApp.Services
{
    public sealed class MqttService : IDisposable
    {
        // =====================================================
        // MQTT FACTORY + CLIENT
        // =====================================================

        private readonly MqttClientFactory _factory;

        private readonly IMqttClient _client;

        private readonly MqttClientOptions _options;


        private readonly SemaphoreSlim _connectionLock =
            new SemaphoreSlim(
                1,
                1
            );


        // =====================================================
        // STATE
        // =====================================================

        private bool _disposed;

        private bool _manualDisconnect;


        // =====================================================
        // TOPICS
        // =====================================================

        public const string EntryRequestTopic =
            "smartparking/gate/entry/request";

        public const string EntryResultTopic =
            "smartparking/gate/entry/result";

        public const string ExitRequestTopic =
            "smartparking/gate/exit/request";

        public const string ExitResultTopic =
            "smartparking/gate/exit/result";

        public const string SlotStatusTopic =
            "smartparking/slots/+/status";

        public const string SystemStatusTopic =
            "smartparking/system/status";


        // =====================================================
        // EVENTS
        // =====================================================

        public event EventHandler<MqttMessageReceivedEventArgs>?
            MessageReceived;


        public event EventHandler?
            Connected;


        public event EventHandler?
            Disconnected;


        // =====================================================
        // PROPERTIES
        // =====================================================

        public bool IsConnected =>
            _client.IsConnected;


        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public MqttService()
        {
            string brokerHost =
                Environment.GetEnvironmentVariable(
                    "SMARTPARKING_MQTT_HOST"
                )
                ??
                "broker.hivemq.com";


            string portText =
                Environment.GetEnvironmentVariable(
                    "SMARTPARKING_MQTT_PORT"
                )
                ??
                "1883";


            string? username =
                Environment.GetEnvironmentVariable(
                    "SMARTPARKING_MQTT_USER"
                );


            string? password =
                Environment.GetEnvironmentVariable(
                    "SMARTPARKING_MQTT_PASSWORD"
                );


            string tlsText =
                Environment.GetEnvironmentVariable(
                    "SMARTPARKING_MQTT_TLS"
                )
                ??
                "false";


            if (!int.TryParse(
                    portText,
                    out int brokerPort))
            {
                throw new InvalidOperationException(
                    "SMARTPARKING_MQTT_PORT không hợp lệ."
                );
            }


            bool useTls =
                bool.TryParse(
                    tlsText,
                    out bool tlsValue
                )
                &&
                tlsValue;


            string clientId =
                $"SmartParking-WPF-{Guid.NewGuid():N}";


            // =================================================
            // FACTORY
            // =================================================

            _factory =
                new MqttClientFactory();


            // =================================================
            // CLIENT
            // =================================================

            _client =
                _factory.CreateMqttClient();


            // =================================================
            // EVENT HANDLERS
            // =================================================

            _client.ApplicationMessageReceivedAsync +=
                HandleMessageReceivedAsync;


            _client.ConnectedAsync +=
                HandleConnectedAsync;


            _client.DisconnectedAsync +=
                HandleDisconnectedAsync;


            // =================================================
            // OPTIONS
            // =================================================

            MqttClientOptionsBuilder builder =
                new MqttClientOptionsBuilder()
                    .WithClientId(
                        clientId
                    )
                    .WithTcpServer(
                        brokerHost,
                        brokerPort
                    )
                    .WithCleanSession()
                    .WithKeepAlivePeriod(
                        TimeSpan.FromSeconds(
                            30
                        )
                    );


            // =================================================
            // USERNAME + PASSWORD
            // =================================================

            if (!string.IsNullOrWhiteSpace(
                    username
                ))
            {
                builder.WithCredentials(
                    username,
                    password
                    ??
                    string.Empty
                );
            }


            // =================================================
            // TLS
            // =================================================

            if (useTls)
            {
                builder.WithTlsOptions(
                    tlsOptions =>
                    {
                        tlsOptions.UseTls(
                            true
                        );
                    }
                );
            }


            _options =
                builder.Build();
        }


        // =====================================================
        // CONNECT
        // =====================================================

        public async Task ConnectAsync(
            CancellationToken cancellationToken =
                default)
        {
            ThrowIfDisposed();


            if (_client.IsConnected)
            {
                return;
            }


            await _connectionLock.WaitAsync(
                cancellationToken
            );


            try
            {
                if (_client.IsConnected)
                {
                    return;
                }


                _manualDisconnect =
                    false;


                await _client.ConnectAsync(
                    _options,
                    cancellationToken
                );


                await SubscribeDefaultTopicsAsync(
                    cancellationToken
                );


                await PublishAsync(
                    SystemStatusTopic,
                    "online",
                    true,
                    cancellationToken
                );
            }
            finally
            {
                _connectionLock.Release();
            }
        }


        // =====================================================
        // DISCONNECT
        // =====================================================

        public async Task DisconnectAsync()
        {
            if (_disposed)
            {
                return;
            }


            _manualDisconnect =
                true;


            if (!_client.IsConnected)
            {
                return;
            }


            try
            {
                await PublishAsync(
                    SystemStatusTopic,
                    "offline",
                    true
                );
            }
            catch
            {
                // Không chặn quá trình disconnect.
            }


            MqttClientDisconnectOptions disconnectOptions =
                _factory
                    .CreateClientDisconnectOptionsBuilder()
                    .Build();


            await _client.DisconnectAsync(
                disconnectOptions,
                CancellationToken.None
            );
        }


        // =====================================================
        // SUBSCRIBE DEFAULT TOPICS
        // =====================================================

        private async Task SubscribeDefaultTopicsAsync(
            CancellationToken cancellationToken)
        {
            if (!_client.IsConnected)
            {
                return;
            }


            MqttClientSubscribeOptions subscribeOptions =
                _factory
                    .CreateSubscribeOptionsBuilder()

                    .WithTopicFilter(
                        filter =>
                        {
                            filter
                                .WithTopic(
                                    EntryRequestTopic
                                )
                                .WithAtLeastOnceQoS();
                        }
                    )

                    .WithTopicFilter(
                        filter =>
                        {
                            filter
                                .WithTopic(
                                    ExitRequestTopic
                                )
                                .WithAtLeastOnceQoS();
                        }
                    )

                    .WithTopicFilter(
                        filter =>
                        {
                            filter
                                .WithTopic(
                                    SlotStatusTopic
                                )
                                .WithAtLeastOnceQoS();
                        }
                    )

                    .Build();


            await _client.SubscribeAsync(
                subscribeOptions,
                cancellationToken
            );
        }


        // =====================================================
        // PUBLISH
        // =====================================================

        public async Task PublishAsync(
            string topic,
            string payload,
            bool retain = false,
            CancellationToken cancellationToken =
                default)
        {
            ThrowIfDisposed();


            if (!_client.IsConnected)
            {
                throw new InvalidOperationException(
                    "MQTT chưa kết nối tới broker."
                );
            }


            MqttApplicationMessage message =
                new MqttApplicationMessageBuilder()
                    .WithTopic(
                        topic
                    )
                    .WithPayload(
                        payload
                    )
                    .WithQualityOfServiceLevel(
                        MqttQualityOfServiceLevel.AtLeastOnce
                    )
                    .WithRetainFlag(
                        retain
                    )
                    .Build();


            await _client.PublishAsync(
                message,
                cancellationToken
            );
        }


        // =====================================================
        // MESSAGE RECEIVED
        // =====================================================

        private Task HandleMessageReceivedAsync(
            MqttApplicationMessageReceivedEventArgs e)
        {
            string topic =
                e.ApplicationMessage.Topic
                ??
                string.Empty;


            string payload =
                e.ApplicationMessage
                    .ConvertPayloadToString()
                ??
                string.Empty;


            MqttMessageReceivedEventArgs args =
                new MqttMessageReceivedEventArgs(
                    topic,
                    payload
                );


            MessageReceived?.Invoke(
                this,
                args
            );


            return Task.CompletedTask;
        }


        // =====================================================
        // CONNECTED EVENT
        // =====================================================

        private Task HandleConnectedAsync(
            MqttClientConnectedEventArgs e)
        {
            Connected?.Invoke(
                this,
                EventArgs.Empty
            );


            return Task.CompletedTask;
        }


        // =====================================================
        // DISCONNECTED EVENT
        // =====================================================

        private async Task HandleDisconnectedAsync(
            MqttClientDisconnectedEventArgs e)
        {
            Disconnected?.Invoke(
                this,
                EventArgs.Empty
            );


            if (_manualDisconnect ||
                _disposed)
            {
                return;
            }


            await Task.Delay(
                TimeSpan.FromSeconds(
                    5
                )
            );


            if (_manualDisconnect ||
                _disposed)
            {
                return;
            }


            try
            {
                await ConnectAsync();
            }
            catch
            {
                // Broker vẫn chưa sẵn sàng.
                // Sau này mình sẽ nâng thành retry loop.
            }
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


            try
            {
                if (_client.IsConnected)
                {
                    MqttClientDisconnectOptions disconnectOptions =
                        _factory
                            .CreateClientDisconnectOptionsBuilder()
                            .Build();


                    _client
                        .DisconnectAsync(
                            disconnectOptions,
                            CancellationToken.None
                        )
                        .GetAwaiter()
                        .GetResult();
                }
            }
            catch
            {
                // Không chặn quá trình đóng ứng dụng.
            }


            _client.Dispose();

            _connectionLock.Dispose();
        }


        // =====================================================
        // GUARD
        // =====================================================

        private void ThrowIfDisposed()
        {
            ObjectDisposedException.ThrowIf(
                _disposed,
                this
            );
        }
    }


    // =========================================================
    // MQTT MESSAGE EVENT ARGS
    // =========================================================

    public sealed class MqttMessageReceivedEventArgs
        : EventArgs
    {
        public string Topic
        {
            get;
        }


        public string Payload
        {
            get;
        }


        public MqttMessageReceivedEventArgs(
            string topic,
            string payload)
        {
            Topic =
                topic;


            Payload =
                payload;
        }
    }
}
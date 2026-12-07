using System;
using System.Diagnostics;
using System.Windows;

using SmartParking.DesktopApp.Services;
using SmartParking.Infrastructure.Data;

namespace SmartParking.DesktopApp
{
    public partial class App : System.Windows.Application
    {
        // =====================================================
        // MQTT
        // =====================================================

        public static MqttService? Mqtt
        {
            get;
            private set;
        }


        private MqttParkingHandler? _mqttParkingHandler;


        // =====================================================
        // APPLICATION START
        // =====================================================

        protected override async void OnStartup(
            StartupEventArgs e)
        {
            base.OnStartup(
                e
            );


            // =================================================
            // DATABASE
            // =================================================

            try
            {
                using SmartParkingDbContext db =
                    new SmartParkingDbContext();


                ParkingDataSeeder.EnsureParkingLayout(
                    db
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể kết nối hoặc khởi tạo Aiven MySQL.\n\n"
                    +
                    ex.Message,
                    "Smart Parking",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );


                Shutdown();

                return;
            }


            // =================================================
            // MQTT
            // =================================================

            try
            {
                Mqtt =
                    new MqttService();


                _mqttParkingHandler =
                    new MqttParkingHandler();


                Mqtt.Connected +=
                    Mqtt_Connected;


                Mqtt.Disconnected +=
                    Mqtt_Disconnected;


                Mqtt.MessageReceived +=
                    Mqtt_MessageReceived;


                await Mqtt.ConnectAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "[MQTT] Startup error:"
                );


                Debug.WriteLine(
                    ex
                );
            }
        }


        // =====================================================
        // MQTT CONNECTED
        // =====================================================

        private static void Mqtt_Connected(
            object? sender,
            EventArgs e)
        {
            Debug.WriteLine(
                "[MQTT] Connected."
            );
        }


        // =====================================================
        // MQTT DISCONNECTED
        // =====================================================

        private static void Mqtt_Disconnected(
            object? sender,
            EventArgs e)
        {
            Debug.WriteLine(
                "[MQTT] Disconnected."
            );
        }


        // =====================================================
        // MQTT MESSAGE RECEIVED
        // =====================================================

        private async void Mqtt_MessageReceived(
            object? sender,
            MqttMessageReceivedEventArgs e)
        {
            try
            {
                Debug.WriteLine(
                    $"[MQTT] Topic: {e.Topic}"
                );


                Debug.WriteLine(
                    $"[MQTT] Payload: {e.Payload}"
                );


                if (Mqtt ==
                        null
                    ||
                    _mqttParkingHandler ==
                        null)
                {
                    return;
                }


                // =============================================
                // HANDLE BUSINESS LOGIC
                // =============================================

                await _mqttParkingHandler.HandleAsync(
                    Mqtt,
                    e.Topic,
                    e.Payload
                );


                // =============================================
                // REFRESH DASHBOARD AFTER ENTRY / EXIT
                // =============================================

                if (e.Topic ==
                        MqttService.EntryRequestTopic
                    ||
                    e.Topic ==
                        MqttService.ExitRequestTopic)
                {
                    RefreshOpenDashboards();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "[MQTT] Handle message error:"
                );


                Debug.WriteLine(
                    ex
                );
            }
        }


        // =====================================================
        // REFRESH OPEN DASHBOARD WINDOWS
        // =====================================================

        private static void RefreshOpenDashboards()
        {
            System.Windows.Application? application =
                System.Windows.Application.Current;


            if (application ==
                null)
            {
                return;
            }


            application.Dispatcher.BeginInvoke(
                new Action(
                    () =>
                    {
                        foreach (Window window
                                 in application.Windows)
                        {
                            if (window
                                is DashboardWindow dashboard)
                            {
                                dashboard.RefreshFromMqtt();
                            }
                        }
                    }
                )
            );
        }


        // =====================================================
        // APPLICATION EXIT
        // =====================================================

        protected override void OnExit(
            ExitEventArgs e)
        {
            try
            {
                if (Mqtt !=
                    null)
                {
                    Mqtt.DisconnectAsync()
                        .GetAwaiter()
                        .GetResult();


                    Mqtt.Dispose();


                    Mqtt =
                        null;
                }
            }
            catch
            {
                // Không chặn quá trình đóng app.
            }


            base.OnExit(
                e
            );
        }
    }
}
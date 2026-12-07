using System;
using System.Threading;
using System.Windows;

namespace SmartParking.IotSimulator
{
    public partial class App : Application
    {
        private Mutex? _singleInstanceMutex;

        private bool _ownsSingleInstanceMutex;


        protected override void OnStartup(
            StartupEventArgs e)
        {
            const string mutexName =
                @"Local\SmartParking.IotSimulator.SingleInstance";


            _singleInstanceMutex =
                new Mutex(
                    false,
                    mutexName
                );


            try
            {
                _ownsSingleInstanceMutex =
                    _singleInstanceMutex.WaitOne(
                        TimeSpan.Zero,
                        false
                    );
            }
            catch (AbandonedMutexException)
            {
                _ownsSingleInstanceMutex =
                    true;
            }


            if (!_ownsSingleInstanceMutex)
            {
                MessageBox.Show(
                    "IoT Simulator đang được mở.",
                    "IoT Simulator",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );


                Shutdown();

                return;
            }


            base.OnStartup(
                e
            );
        }


        protected override void OnExit(
            ExitEventArgs e)
        {
            try
            {
                if (_ownsSingleInstanceMutex)
                {
                    _singleInstanceMutex?
                        .ReleaseMutex();
                }
            }
            catch
            {
            }


            try
            {
                _singleInstanceMutex?
                    .Dispose();
            }
            catch
            {
            }


            _singleInstanceMutex =
                null;


            base.OnExit(
                e
            );
        }
    }
}
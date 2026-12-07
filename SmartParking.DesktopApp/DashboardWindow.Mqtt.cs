using System;

namespace SmartParking.DesktopApp
{
    public partial class DashboardWindow
    {
        public void RefreshFromMqtt()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(
                    new Action(
                        RefreshFromMqtt
                    )
                );

                return;
            }


            LoadDashboard();
        }
    }
}
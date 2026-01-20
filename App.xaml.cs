// File: Plustek.Dashboard/App.xaml.cs
using System.Windows;

namespace Plustek.Dashboard {
    public partial class App : Application {
        protected override void OnStartup(StartupEventArgs e) {
            base.OnStartup(e);

            // Ensure database directory exists
            string scansDir = System.IO.Path.Combine(
                System.AppDomain.CurrentDomain.BaseDirectory,
                "scans"
            );

            if (!System.IO.Directory.Exists(scansDir)) {
                System.IO.Directory.CreateDirectory(scansDir);
            }
        }
    }
}
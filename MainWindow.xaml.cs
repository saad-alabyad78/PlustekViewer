using Plustek.Dashboard.Models;
using Plustek.Dashboard.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace Plustek.Dashboard {
    public partial class MainWindow : Window {
        private readonly string _databasePath;
        private readonly string _scansDirectory;

        public MainWindow() {
            InitializeComponent();

            // Set DataContext to ViewModel
            _databasePath = System.IO.Path.Combine(
                System.AppDomain.CurrentDomain.BaseDirectory,
                "scans",
                "SyrianIDDatabase.xlsx"
            );

            _scansDirectory = System.IO.Path.Combine(
                System.AppDomain.CurrentDomain.BaseDirectory,
                "scans"
            );

            DataContext = new MainViewModel(_databasePath);

            // Load data on startup if database exists
            Loaded += async (s, e) => {
                var viewModel = DataContext as MainViewModel;
                if (viewModel != null && System.IO.File.Exists(_databasePath)) {
                    await viewModel.LoadDataAsync();
                }
            };
        }

        private void ViewButton_Click(object sender, RoutedEventArgs e) {
            var button = sender as Button;
            if (button?.Tag is DatabaseRecord record) {
                var detailWindow = new RecordDetailWindow(record, _scansDirectory) {
                    Owner = this
                };
                detailWindow.ShowDialog();
            }
        }
    }
}
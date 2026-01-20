// File: Plustek.Dashboard/ViewModels/MainViewModel.cs
using Plustek.Dashboard.Models;
using Plustek.Dashboard.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;

namespace Plustek.Dashboard.ViewModels {
    public class MainViewModel : INotifyPropertyChanged {
        private readonly ExcelDatabaseService _excelService;
        private readonly ImportExportService _importExportService;

        private ObservableCollection<DatabaseRecord> _allRecords;
        private ObservableCollection<DatabaseRecord> _filteredRecords;
        private ObservableCollection<DatabaseRecord> _pagedRecords;
        private FilterCriteria _currentFilter;
        private bool _isLoading;
        private string _statusMessage = "Ready";
        private int _recordCount;
        private string _searchText = string.Empty;
        private DateTime? _fromDate;
        private DateTime? _toDate;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private const int PageSize = 15;

        public MainViewModel(string databasePath) {
            _excelService = new ExcelDatabaseService(databasePath);
            _importExportService = new ImportExportService(databasePath);

            _allRecords = new ObservableCollection<DatabaseRecord>();
            _filteredRecords = new ObservableCollection<DatabaseRecord>();
            _pagedRecords = new ObservableCollection<DatabaseRecord>();
            _currentFilter = new FilterCriteria();

            // Initialize commands
            LoadDataCommand = new RelayCommand(async _ => await LoadDataAsync());
            ExportCommand = new RelayCommand(async _ => await ExportDatabaseAsync(), _ => !IsLoading);
            ImportCommand = new RelayCommand(async _ => await ImportDatabaseAsync(), _ => !IsLoading);
            ApplyFilterCommand = new RelayCommand(_ => ApplyFilter());
            ClearFilterCommand = new RelayCommand(_ => ClearFilter());
            RefreshCommand = new RelayCommand(async _ => await LoadDataAsync());
            FirstPageCommand = new RelayCommand(_ => GoToFirstPage(), _ => CurrentPage > 1);
            PreviousPageCommand = new RelayCommand(_ => GoToPreviousPage(), _ => CurrentPage > 1);
            NextPageCommand = new RelayCommand(_ => GoToNextPage(), _ => CurrentPage < TotalPages);
            LastPageCommand = new RelayCommand(_ => GoToLastPage(), _ => CurrentPage < TotalPages);
        }

        // Properties
        public ObservableCollection<DatabaseRecord> PagedRecords {
            get => _pagedRecords;
            set {
                _pagedRecords = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<DatabaseRecord> FilteredRecords {
            get => _filteredRecords;
            set {
                _filteredRecords = value;
                OnPropertyChanged();
            }
        }

        public int CurrentPage {
            get => _currentPage;
            set {
                _currentPage = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PageInfo));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public int TotalPages {
            get => _totalPages;
            set {
                _totalPages = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PageInfo));
            }
        }

        public string PageInfo => $"Page {CurrentPage} of {TotalPages}";

        public bool IsLoading {
            get => _isLoading;
            set {
                _isLoading = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string StatusMessage {
            get => _statusMessage;
            set {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        public int RecordCount {
            get => _recordCount;
            set {
                _recordCount = value;
                OnPropertyChanged();
            }
        }

        public string SearchText {
            get => _searchText;
            set {
                _searchText = value;
                OnPropertyChanged();
                _currentFilter.SearchText = value;
            }
        }

        public DateTime? FromDate {
            get => _fromDate;
            set {
                _fromDate = value;
                OnPropertyChanged();
                _currentFilter.FromDate = value;
            }
        }

        public DateTime? ToDate {
            get => _toDate;
            set {
                _toDate = value;
                OnPropertyChanged();
                _currentFilter.ToDate = value;
            }
        }

        // Commands
        public ICommand LoadDataCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand ImportCommand { get; }
        public ICommand ApplyFilterCommand { get; }
        public ICommand ClearFilterCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand FirstPageCommand { get; }
        public ICommand PreviousPageCommand { get; }
        public ICommand NextPageCommand { get; }
        public ICommand LastPageCommand { get; }

        // Methods
        public async Task LoadDataAsync() {
            IsLoading = true;
            StatusMessage = "Loading records...";

            try {
                var records = await _excelService.LoadRecordsAsync();

                _allRecords.Clear();
                foreach (var record in records) {
                    _allRecords.Add(record);
                }

                ApplyFilter();

                StatusMessage = $"Loaded {records.Count} records";
            }
            catch (Exception ex) {
                StatusMessage = $"Error loading data: {ex.Message}";
                MessageBox.Show($"Failed to load data:\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally {
                IsLoading = false;
            }
        }

        public void ApplyFilter() {
            var filtered = _allRecords.AsEnumerable();

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(_currentFilter.SearchText)) {
                string search = _currentFilter.SearchText.ToLower();
                filtered = filtered.Where(r =>
                    r.NationalId.ToLower().Contains(search) ||
                    r.FirstName.ToLower().Contains(search) ||
                    r.FatherName.ToLower().Contains(search) ||
                    r.LastName.ToLower().Contains(search) ||
                    r.MotherName.ToLower().Contains(search) ||
                    r.BirthInfo.ToLower().Contains(search)
                );
            }

            // Apply date filter
            if (_currentFilter.FromDate.HasValue) {
                filtered = filtered.Where(r => r.ScannedAt >= _currentFilter.FromDate.Value);
            }

            if (_currentFilter.ToDate.HasValue) {
                var endOfDay = _currentFilter.ToDate.Value.AddDays(1).AddSeconds(-1);
                filtered = filtered.Where(r => r.ScannedAt <= endOfDay);
            }

            var result = filtered.ToList();

            FilteredRecords.Clear();
            foreach (var record in result) {
                FilteredRecords.Add(record);
            }

            RecordCount = result.Count;

            // Reset to first page when filter changes
            CurrentPage = 1;
            CalculatePagination();

            if (_currentFilter.HasActiveFilters()) {
                StatusMessage = $"Showing {result.Count} of {_allRecords.Count} records";
            } else {
                StatusMessage = $"Showing {result.Count} records";
            }
        }

        private void CalculatePagination() {
            TotalPages = (int)Math.Ceiling((double)FilteredRecords.Count / PageSize);
            if (TotalPages == 0) TotalPages = 1;

            LoadPage();
        }

        private void LoadPage() {
            var pageData = FilteredRecords
                .Skip((CurrentPage - 1) * PageSize)
                .Take(PageSize)
                .ToList();

            PagedRecords.Clear();
            foreach (var record in pageData) {
                PagedRecords.Add(record);
            }
        }

        private void GoToFirstPage() {
            CurrentPage = 1;
            LoadPage();
        }

        private void GoToPreviousPage() {
            if (CurrentPage > 1) {
                CurrentPage--;
                LoadPage();
            }
        }

        private void GoToNextPage() {
            if (CurrentPage < TotalPages) {
                CurrentPage++;
                LoadPage();
            }
        }

        private void GoToLastPage() {
            CurrentPage = TotalPages;
            LoadPage();
        }

        public void ClearFilter() {
            _currentFilter.Clear();
            SearchText = string.Empty;
            FromDate = null;
            ToDate = null;
            ApplyFilter();
        }

        public async Task ExportDatabaseAsync() {
            try {
                var saveFileDialog = new SaveFileDialog {
                    Title = "Export Database and Images",
                    Filter = "ZIP Archive (*.zip)|*.zip",
                    FileName = $"SyrianID_Export_{DateTime.Now:yyyyMMdd_HHmmss}.zip",
                    DefaultExt = "zip"
                };

                if (saveFileDialog.ShowDialog() != true) {
                    StatusMessage = "Export cancelled";
                    return;
                }

                IsLoading = true;
                StatusMessage = "Exporting database and images...";

                string exportPath = await _importExportService.ExportDatabaseAsync(saveFileDialog.FileName);

                StatusMessage = $"Export completed: {System.IO.Path.GetFileName(exportPath)}";

                var result = MessageBox.Show(
                    $"Export successful!\n\nFile saved to:\n{exportPath}\n\nDo you want to open the folder?",
                    "Export Complete",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information
                );

                if (result == MessageBoxResult.Yes) {
                    System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{exportPath}\"");
                }
            }
            catch (Exception ex) {
                StatusMessage = $"Export failed: {ex.Message}";
                MessageBox.Show($"Export failed:\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally {
                IsLoading = false;
            }
        }

        public async Task ImportDatabaseAsync() {
            try {
                // Select ZIP file
                var openFileDialog = new OpenFileDialog {
                    Title = "Select Database ZIP Archive",
                    Filter = "ZIP Archive (*.zip)|*.zip",
                    DefaultExt = "zip"
                };

                if (openFileDialog.ShowDialog() != true) {
                    StatusMessage = "Import cancelled";
                    return;
                }

                var settings = new ImportSettings {
                    ZipFilePath = openFileDialog.FileName,
                    FromDate = null,
                    ToDate = null,
                    UniqueOnly = false
                };

                IsLoading = true;
                StatusMessage = "Importing database...";

                var result = await _importExportService.ImportDatabaseAsync(settings);

                if (result.Success) {
                    StatusMessage = result.GetSummary();
                    MessageBox.Show(result.GetSummary(), "Import Complete",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    // Reload data
                    await LoadDataAsync();
                } else {
                    StatusMessage = $"Import failed: {result.ErrorMessage}";
                    MessageBox.Show($"Import failed:\n{result.ErrorMessage}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex) {
                StatusMessage = $"Import failed: {ex.Message}";
                MessageBox.Show($"Import failed:\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally {
                IsLoading = false;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // Simple RelayCommand implementation
    public class RelayCommand : ICommand {
        private readonly Action<object?> _execute;
        private readonly Predicate<object?>? _canExecute;

        public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null) {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

        public void Execute(object? parameter) => _execute(parameter);

        public event EventHandler? CanExecuteChanged {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
}
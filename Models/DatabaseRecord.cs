using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Plustek.Dashboard.Models {
    public class DatabaseRecord : INotifyPropertyChanged {
        private string _nationalId = string.Empty;
        private string _firstName = string.Empty;
        private string _fatherName = string.Empty;
        private string _lastName = string.Empty;
        private string _motherName = string.Empty;
        private string _birthInfo = string.Empty;
        private DateTime _scannedAt;

        public string NationalId {
            get => _nationalId;
            set {
                _nationalId = value;
                OnPropertyChanged();
            }
        }

        public string FirstName {
            get => _firstName;
            set {
                _firstName = value;
                OnPropertyChanged();
            }
        }

        public string FatherName {
            get => _fatherName;
            set {
                _fatherName = value;
                OnPropertyChanged();
            }
        }

        public string LastName {
            get => _lastName;
            set {
                _lastName = value;
                OnPropertyChanged();
            }
        }

        public string MotherName {
            get => _motherName;
            set {
                _motherName = value;
                OnPropertyChanged();
            }
        }

        public string BirthInfo {
            get => _birthInfo;
            set {
                _birthInfo = value;
                OnPropertyChanged();
            }
        }

        public DateTime ScannedAt {
            get => _scannedAt;
            set {
                _scannedAt = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ScannedAtFormatted));
            }
        }

        public string ScannedAtFormatted => ScannedAt.ToString("yyyy-MM-dd HH:mm:ss");

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
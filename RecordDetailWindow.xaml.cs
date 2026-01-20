// File: Plustek.Dashboard/RecordDetailWindow.xaml.cs
using Plustek.Dashboard.Models;
using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Plustek.Dashboard {
    public partial class RecordDetailWindow : Window {
        private readonly string _scansDirectory;

        public RecordDetailWindow(DatabaseRecord record, string scansDirectory) {
            InitializeComponent();
            
            _scansDirectory = scansDirectory;
            DataContext = record;
            
            LoadImages(record.NationalId);
        }

        private void LoadImages(string nationalId) {
            string idFolder = Path.Combine(_scansDirectory, nationalId);

            // Try to load front image (try multiple naming conventions)
            string[] frontNames = { "front_face.jpg", "front.jpg", "Front_Face.jpg", "Front.jpg" };
            bool frontLoaded = false;
            
            foreach (var name in frontNames) {
                string frontPath = Path.Combine(idFolder, name);
                if (File.Exists(frontPath)) {
                    try {
                        FrontImage.Source = LoadImage(frontPath);
                        FrontImageStatus.Text = "Front face image";
                        FrontImageStatus.Foreground = System.Windows.Media.Brushes.Green;
                        frontLoaded = true;
                        break;
                    } catch {
                        FrontImageStatus.Text = "Error loading front image";
                        FrontImageStatus.Foreground = System.Windows.Media.Brushes.Red;
                        frontLoaded = true;
                        break;
                    }
                }
            }
            
            if (!frontLoaded) {
                FrontImageStatus.Text = "No front image found";
                FrontImageStatus.Foreground = System.Windows.Media.Brushes.Gray;
            }

            // Try to load back image (try multiple naming conventions)
            string[] backNames = { "back_face.jpg", "back.jpg", "Back_Face.jpg", "Back.jpg" };
            bool backLoaded = false;
            
            foreach (var name in backNames) {
                string backPath = Path.Combine(idFolder, name);
                if (File.Exists(backPath)) {
                    try {
                        BackImage.Source = LoadImage(backPath);
                        BackImageStatus.Text = "Back face image";
                        BackImageStatus.Foreground = System.Windows.Media.Brushes.Green;
                        backLoaded = true;
                        break;
                    } catch {
                        BackImageStatus.Text = "Error loading back image";
                        BackImageStatus.Foreground = System.Windows.Media.Brushes.Red;
                        backLoaded = true;
                        break;
                    }
                }
            }
            
            if (!backLoaded) {
                BackImageStatus.Text = "No back image found";
                BackImageStatus.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        private BitmapImage LoadImage(string path) {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) {
            Close();
        }
    }
}
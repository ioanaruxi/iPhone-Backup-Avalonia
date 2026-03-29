using CommunityToolkit.Mvvm.ComponentModel;
using System;
using Avalonia.Media.Imaging;

namespace MyBackupApp.Models
{
    public partial class PhotoItem : ObservableObject
    {
        // -----------------------
        // Proprietăți Imutabile (setate la citirea de pe iPhone)
        // -----------------------
        public string Name { get; set; }
        public string SourcePath { get; set; }
        public DateTime DateTaken { get; set; }
        public long SizeInBytes { get; set; }

        /// Miniatura imaginii pentru afișarea în lista de preview.
        /// Folosim tipul Avalonia.Media.Imaging.Bitmap.
        public string FileTypeIcon
        {
            get
            {
                var ext = System.IO.Path.GetExtension(Name).ToLower();
                return (ext == ".mov" || ext == ".mp4") ? "🎥" : "📸";
            }
        }

        // 2. Dimensiunea formatată frumos (ex: "5.2 MB")
        public string FormattedSize => $"{Math.Round(SizeInBytes / 1024.0 / 1024.0, 2)} MB";

        // -----------------------
        // Proprietăți Mutabile (Starea și Selectarea, folosesc [ObservableProperty] pentru UI)
        // -----------------------
        [ObservableProperty]
        private bool _isSelected = true; // Implicit, toate sunt selectate la încărcare

        [ObservableProperty]
        private string _status = "Pending";

        
    }
}
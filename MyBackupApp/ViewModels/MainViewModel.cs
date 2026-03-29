using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyBackupApp.Models;
using MyBackupApp.Services;

namespace MyBackupApp.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly IPhotoDeviceService _deviceService;



    // --- VARIABILE PENTRU DATE (FOLDERE) ---
    [ObservableProperty] private string _sourcePath = "Se caută dispozitiv...";
    [ObservableProperty] private string _destinationPath = string.Empty;
    // Opțiune pentru organizare foldere
    [ObservableProperty] private bool _organizeByDate = true; // Implicit activat
                                         // --- VARIABILE PENTRU INTERFAȚĂ (STATS) ---

    // Mesajul de sus (ex: "Gata de scanare")
    [ObservableProperty] 
    private string _statusMessage = "Așteptare acțiune utilizator...";

    // Câte fișiere sunt bifate
    [ObservableProperty] 
    private int _selectedFileCount;

    // --- PROPRIETATE NOUĂ PENTRU PREVIZUALIZARE ---
    // Aceasta reține elementul pe care ai dat Click în listă (highlighted)
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedPreview))] // Notifică UI-ul când se schimbă
    private PhotoItem? _selectedPreviewPhoto;

    // Proprietate ajutătoare ca să știm dacă afișăm panoul de detalii sau nu
    public bool HasSelectedPreview => SelectedPreviewPhoto != null;

    // Statistici detaliate pentru carduri
    [ObservableProperty] private int _photoCount;
    [ObservableProperty] private int _videoCount;
    [ObservableProperty] private int _successfullyCopiedCount;

    // Progresul (0-100)
    [ObservableProperty] private double _backupProgressPercentage;

    // Blocarea butoanelor când rulează backup-ul
    [ObservableProperty] 
    [NotifyPropertyChangedFor(nameof(IsNotBackupRunning))] // Notifică inversul
    private bool _isBackupRunning = false;

    // Proprietate ajutătoare pentru a dezactiva butoanele (!IsBackupRunning)
    public bool IsNotBackupRunning => !IsBackupRunning;

    public ObservableCollection<PhotoItem> Photos { get; } = new();
    // Lista de foldere care va apărea pe ecran
    public ObservableCollection<FolderItem> Folders { get; } = new();

    // Să știm dacă panoul de foldere e vizibil
    [ObservableProperty] private bool _hasFolders = false;

    public MainViewModel(IPhotoDeviceService deviceService)
    {
        _deviceService = deviceService;
    }

    // --- COMENZI ---
    [RelayCommand]
    private async Task ScanFolders()
    {
        IsBackupRunning = true;
        Folders.Clear();
        Photos.Clear();
        HasFolders = false;
        StatusMessage = "🔍 Caut foldere pe iPhone...";

        var results = await _deviceService.GetFoldersAsync((message) =>
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() => StatusMessage = message);
        });

        foreach (var f in results) Folders.Add(f);

        if (Folders.Count > 0) HasFolders = true;

        IsBackupRunning = false;
    }

    [RelayCommand]
    private async Task PerformScan()
    {
        var selectedFolders = Folders.Where(f => f.IsSelected).Select(f => f.FullPath).ToList();

        if (selectedFolders.Count == 0)
        {
            StatusMessage = "⚠️ Bifează cel puțin un folder din stânga!";
            return;
        }

        IsBackupRunning = true;
        Photos.Clear();

        var results = await _deviceService.GetImagesFromSelectedFoldersAsync(selectedFolders, (count, message, newPhoto) =>
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (count > 0) StatusMessage = $"⚡ {message} ({count} găsite)";
                else StatusMessage = $"⏳ {message}";

                if (newPhoto != null) Photos.Add(newPhoto);
            });
        });

        // La final, facem curățenia
        StatusMessage = "🧹 Curăț duplicatele Live Photos...";

        var imageNames = Photos.Where(p => p.Name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || p.Name.EndsWith(".heic", StringComparison.OrdinalIgnoreCase))
            .Select(p => System.IO.Path.GetFileNameWithoutExtension(p.Name)).ToHashSet();

        var livePhotosToRemove = Photos.Where(p => p.Name.EndsWith(".mov", StringComparison.OrdinalIgnoreCase) && imageNames.Contains(System.IO.Path.GetFileNameWithoutExtension(p.Name))).ToList();

        foreach (var item in livePhotosToRemove) Photos.Remove(item);

        PhotoCount = Photos.Count(p => p.FileTypeIcon == "📸");
        VideoCount = Photos.Count(p => p.FileTypeIcon == "🎥");
        SelectedFileCount = Photos.Count;

        if (Photos.Count > 0) StatusMessage = $"✅ Gata! {Photos.Count} fișiere încărcate pe ecran.";
        else if (!StatusMessage.Contains("Eroare")) StatusMessage = "Nu s-au găsit poze valide în folder.";

        IsBackupRunning = false;
    }

    [RelayCommand]
    private async Task StartBackup()
    {
        if (string.IsNullOrEmpty(DestinationPath))
        {
            StatusMessage = "⚠️ Eroare: Alege folderul destinație!";
            return;
        }

        IsBackupRunning = true;
        StatusMessage = "Calculez dimensiunea totală...";
        BackupProgressPercentage = 0;
        SuccessfullyCopiedCount = 0;
        int skippedCount = 0;

        var itemsToCopy = Photos.Where(p => p.IsSelected).ToList();

        // 🚀 CALCUL NOU PENTRU PROGRES REAL
        long totalBytesToCopy = itemsToCopy.Sum(p => p.SizeInBytes);
        long currentlyCopiedBytes = 0;

        await Task.Run(async () =>
        {
            foreach (var photo in itemsToCopy)
            {
                photo.Status = "Copying...";

                string finalPath;
                if (OrganizeByDate)
                {
                    string yearFolder = photo.DateTaken.Year.ToString();
                    string monthFolder = $"{photo.DateTaken.Month:00}-{photo.DateTaken:MMMM}";
                    finalPath = Path.Combine(DestinationPath, yearFolder, monthFolder, photo.Name);
                }
                else
                {
                    finalPath = Path.Combine(DestinationPath, photo.Name);
                }

                var result = await _deviceService.CopyFileAsync(photo.SourcePath, finalPath);

                if (result.IsSuccessful)
                {
                    photo.Status = result.Status;
                    if (result.Status == "SKIPPED") skippedCount++;
                    else
                    {
                        _successfullyCopiedCount++;
                        OnPropertyChanged(nameof(SuccessfullyCopiedCount));
                    }
                }
                else
                {
                    photo.Status = "FAIL";
                }

                // 🚀 ACTUALIZĂM BARA DE PROGRES PE BAZĂ DE BYTES
                currentlyCopiedBytes += photo.SizeInBytes;

                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    // Convertim în MB pentru a afișa un text drăguț dacă vrei
                    double copiedMB = currentlyCopiedBytes / 1048576.0;
                    double totalMB = totalBytesToCopy / 1048576.0;

                    StatusMessage = $"Se copiază... {copiedMB:F1} MB din {totalMB:F1} MB";
                    BackupProgressPercentage = (double)currentlyCopiedBytes / totalBytesToCopy * 100;
                });
            }
        });

        StatusMessage = $"Finalizat! Copiate: {SuccessfullyCopiedCount}, Sărite: {skippedCount}";
        IsBackupRunning = false;
    }

    // Logica pentru selectare/deselectare totală
    [RelayCommand]
    private void SelectAll()
    {
        foreach (var p in Photos) p.IsSelected = true;
        SelectedFileCount = Photos.Count;
    }

    [RelayCommand]
    private void DeselectAll() 
    {
        foreach (var p in Photos) p.IsSelected = false;
        SelectedFileCount = 0;
    }

    // --- ADĂUGARE PENTRU ACTUALIZARE CONTOR ---
    [RelayCommand]
    private void UpdateSelectionCount()
    {
        // Recalculează câte sunt bifate în acest moment
        SelectedFileCount = Photos.Count(p => p.IsSelected);
    }
}
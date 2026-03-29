using System.Diagnostics;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Styling; // Necesar pentru teme
using MyBackupApp.ViewModels;

namespace MyBackupApp.Views
{
    public partial class MainView : UserControl
    {
        public MainView()
        {
            InitializeComponent();
        }

        private void ChangeTheme_Click(object sender, RoutedEventArgs e)
        {
            // ... (codul vechi pt temă rămâne aici) ...
            var app = Application.Current;
            if (app != null) app.RequestedThemeVariant =
                app.RequestedThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
        }

        // Metoda Generală de ales Foldere
        private async void PickFolder(bool isSource)
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null) return;

            var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = isSource ? "Alege folderul DCIM (Sursă)" : "Alege folderul Backup (Destinație)",
                AllowMultiple = false
            });

            if (folders.Count > 0 && DataContext is MainViewModel vm)
            {
                if (isSource)
                    vm.SourcePath = folders[0].Path.LocalPath;
                else
                    vm.DestinationPath = folders[0].Path.LocalPath;
            }
        }
        private void OnDragOver(object? sender, DragEventArgs e)
        {
            // Acceptăm orice are "Files" SAU "FileGroupDescriptorW" (formatul iPhone)
            if (e.Data.Contains(DataFormats.Files) || e.Data.GetDataFormats().Any(f => f.Contains("FileGroupDescriptor")))
            {
                e.DragEffects = DragDropEffects.Copy;
            }
        }
        private void OnDrop(object? sender, DragEventArgs e)
        {
            Debug.WriteLine("DEBUG: Drop detectat!");
            var vm = DataContext as MainViewModel;
            if (vm == null) return;

            // CAZUL 1: Folder Normal (Desktop, Stick USB)
            if (e.Data.Contains(DataFormats.Files))
            {
                var files = e.Data.GetFiles();
                var path = files?.FirstOrDefault()?.Path.LocalPath;
                if (path != null)
                {
                    Debug.WriteLine($"DEBUG: Cale normală detectată: {path}");
                    vm.SourcePath = path;
                    vm.PerformScanCommand.Execute(null);
                    return;
                }
            }

            // CAZUL 2 (VARIANTA GREA): Fișiere Virtuale (iPhone Direct)
            // iPhone trimite un flux de date numit "FileGroupDescriptorW"
            if (e.Data.GetDataFormats().Contains("FileGroupDescriptorW"))
            {
                Debug.WriteLine("DEBUG: Detectat format Virtual (iPhone)!");

                // Din păcate, citirea acestui format necesită cod "unsafe" și structuri C++
                // Pentru a nu complica codul cu 500 de linii, facem un truc:
                // Încercăm să obținem textul sau metadatele

                // NOTĂ CRITICĂ: 
                // Windows NU permite obținerea căii complete ("Internal Storage\DCIM") prin Drag&Drop simplu.
                // Permite doar copierea conținutului (Stream).

                vm.StatusMessage = "⚠️ Windows nu permite Drag&Drop direct de pe iPhone în aplicații .NET fără iTunes.";
                Debug.WriteLine("DEBUG: Nu se poate extrage calea MTP prin Drag&Drop simplu.");
            }
        }
        // Buton Sursă
        private void BrowseSource_Click(object sender, RoutedEventArgs e) => PickFolder(true);

        // Buton Destinație
        private void BrowseDest_Click(object sender, RoutedEventArgs e) => PickFolder(false);
    }
}
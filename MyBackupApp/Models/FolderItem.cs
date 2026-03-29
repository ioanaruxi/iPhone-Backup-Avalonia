using CommunityToolkit.Mvvm.ComponentModel;

namespace MyBackupApp.Models
{
    // Folosim ObservableObject ca să se actualizeze interfața când punem bifa
    public partial class FolderItem : ObservableObject
    {
        [ObservableProperty] private string _name = string.Empty;
        [ObservableProperty] private string _fullPath = string.Empty;
        [ObservableProperty] private bool _isSelected = true; 
    }
}
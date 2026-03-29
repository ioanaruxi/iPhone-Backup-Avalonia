using MediaDevices;
using MyBackupApp.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MyBackupApp.Services
{
    public class IPhoneUsbService : IPhotoDeviceService
    {
        private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".heic", ".mov", ".mp4", ".dng" };

        // ==========================================================
        // FUNCȚIA 1: ADUCE DOAR FOLDERELE (Super Rapid)
        // ==========================================================
        public async Task<IEnumerable<FolderItem>> GetFoldersAsync(Action<string> progressCallback)
        {
            return await Task.Run<IEnumerable<FolderItem>>(() =>
            {
                var folderList = new List<FolderItem>();
                MediaDevice? targetDevice = null;

                try
                {
                    progressCallback("Caut iPhone...");
                    var devices = MediaDevice.GetDevices();

                    foreach (var d in devices)
                    {
                        try
                        {
                            string name = d.FriendlyName ?? "";
                            if (name.Contains("iPhone") || d.Description.Contains("Apple") || d.DeviceType == DeviceType.Phone)
                            {
                                targetDevice = d; break;
                            }
                        }
                        catch { }
                    }

                    if (targetDevice == null)
                    {
                        progressCallback("Eroare: iPhone negăsit!"); return folderList;
                    }

                    progressCallback($"Conectare la {targetDevice.FriendlyName}...");
                    var connectTask = Task.Run(() => targetDevice.Connect());
                    if (Task.WhenAny(connectTask, Task.Delay(5000)).Result != connectTask)
                    {
                        progressCallback("Eroare: Timeout! Deblochează iPhone."); return folderList;
                    }

                    progressCallback("Citesc structura internă...");
                    var root = targetDevice.GetRootDirectory();
                    MediaDirectoryInfo? internalStorage = root.EnumerateDirectories().FirstOrDefault(d => d.Name.Equals("Internal Storage", StringComparison.OrdinalIgnoreCase));

                    if (internalStorage != null)
                    {
                        var dcimFolder = internalStorage.EnumerateDirectories().FirstOrDefault(d => d.Name.Equals("DCIM", StringComparison.OrdinalIgnoreCase));

                        // Știm din testele anterioare că unele iPhone-uri au DCIM, altele nu
                        var targetFolder = dcimFolder ?? internalStorage;

                        // Extragem toate folderele care conțin poze (de obicei cele care se termină în _a sau au numere)
                        foreach (var subDir in targetFolder.EnumerateDirectories())
                        {
                            // Ignorăm folderele ascunse sau de sistem care nu ne interesează
                            if (!subDir.Name.StartsWith("."))
                            {
                                folderList.Add(new FolderItem { Name = subDir.Name, FullPath = subDir.FullName, IsSelected = true });
                            }
                        }
                        progressCallback($"Gata! Am găsit {folderList.Count} foldere.");
                    }
                    else
                    {
                        progressCallback("Eroare: Nu găsesc [Internal Storage].");
                    }
                }
                catch (Exception ex)
                {
                    progressCallback($"Eroare: {ex.Message}");
                }
                finally { if (targetDevice != null && targetDevice.IsConnected) targetDevice.Disconnect(); }

                // Sortăm folderele invers alfabetic (să apară cele mai noi primele, ex: 2024 înaintea lui 2023)
                return folderList.OrderByDescending(f => f.Name).ToList();
            });
        }

        // ==========================================================
        // FUNCȚIA 2: SCANEAZĂ DOAR FOLDERELE BIFATE (Detaliat)
        // ==========================================================
        public async Task<IEnumerable<PhotoItem>> GetImagesFromSelectedFoldersAsync(List<string> selectedFolderPaths, Action<int, string, PhotoItem?> progressCallback)
        {
            return await Task.Run<IEnumerable<PhotoItem>>(() =>
            {
                var photos = new List<PhotoItem>();
                if (selectedFolderPaths.Count == 0) return photos; // Niciun folder ales

                MediaDevice? targetDevice = null;
                try
                {
                    progressCallback(0, "Reconectare pentru scanare imagini...", null);
                    var devices = MediaDevice.GetDevices();
                    targetDevice = devices.FirstOrDefault(d => d.FriendlyName.Contains("iPhone") || d.Description.Contains("Apple") || d.DeviceType == DeviceType.Phone);

                    if (targetDevice != null)
                    {
                        targetDevice.Connect();
                        progressCallback(0, "Conectat! Extrag imaginile...", null);

                        // În loc să căutăm recursiv pe tot telefonul, mergem DIRECT la folderele pe care le-ai bifat!
                        foreach (var folderPath in selectedFolderPaths)
                        {
                            try
                            {
                                var dirInfo = targetDevice.GetDirectoryInfo(folderPath);
                                ScanMtpDirectory(targetDevice, dirInfo, photos, progressCallback);
                            }
                            catch { /* Folderul a fost probabil șters între timp */ }
                        }
                    }
                }
                catch (Exception ex) { progressCallback(0, $"Eroare critică: {ex.Message}", null); }
                finally { if (targetDevice != null && targetDevice.IsConnected) targetDevice.Disconnect(); }

                // Filtrul "Live Photos"
                progressCallback(0, "Filtrez duplicatele Live Photos (.MOV)...", null);
                var imageNames = photos.Where(p => p.Name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || p.Name.EndsWith(".heic", StringComparison.OrdinalIgnoreCase))
                                       .Select(p => Path.GetFileNameWithoutExtension(p.Name)).ToHashSet();

                var finalPhotos = new List<PhotoItem>();
                foreach (var photo in photos)
                {
                    if (photo.Name.EndsWith(".mov", StringComparison.OrdinalIgnoreCase))
                    {
                        if (imageNames.Contains(Path.GetFileNameWithoutExtension(photo.Name))) continue;
                    }
                    finalPhotos.Add(photo);
                }

                return finalPhotos.OrderByDescending(p => p.DateTaken).ToList();
            });
        }

        private void ScanMtpDirectory(MediaDevice device, MediaDirectoryInfo dirInfo, List<PhotoItem> photos, Action<int, string, PhotoItem?> progressCallback)
        {
            try
            {
                var files = dirInfo.EnumerateFiles();
                foreach (var file in files)
                {
                    string ext = Path.GetExtension(file.Name).ToLower();
                    if (_allowedExtensions.Contains(ext))
                    {
                        var newItem = new PhotoItem
                        {
                            Name = file.Name,
                            SourcePath = "MTP://" + file.FullName,
                            DateTaken = file.CreationTime ?? DateTime.Now,
                            SizeInBytes = (long)file.Length,
                            IsSelected = true,
                            Status = "Pending"
                        };
                        photos.Add(newItem);
                        progressCallback(photos.Count, "Citesc pozele...", newItem);
                    }
                }
            }
            catch { }
        }

        // ==========================================================
        // FUNCȚIA 3: COPIEREA RĂMÂNE LA FEL
        // ==========================================================
        public async Task<TransferResult> CopyFileAsync(string sourcePath, string destinationPath)
        {
            // ... (Codul tău existent pentru copiere)
            return await Task.Run<TransferResult>(() =>
            {
                MediaDevice? targetDevice = null;
                try
                {
                    var destDir = Path.GetDirectoryName(destinationPath);
                    if (!Directory.Exists(destDir)) Directory.CreateDirectory(destDir!);
                    string finalDestPath = destinationPath;
                    string status = "SUCCESS";

                    if (File.Exists(destinationPath))
                    {
                        string dir = Path.GetDirectoryName(destinationPath)!;
                        string name = Path.GetFileNameWithoutExtension(destinationPath);
                        string ext = Path.GetExtension(destinationPath);
                        int c = 1;
                        while (File.Exists(finalDestPath)) { finalDestPath = Path.Combine(dir, $"{name} ({c}){ext}"); c++; }
                        status = "RENAMED";
                    }

                    if (sourcePath.StartsWith("MTP://"))
                    {
                        string realPath = sourcePath.Substring(6);
                        targetDevice = MediaDevice.GetDevices().FirstOrDefault(d => d.FriendlyName.Contains("iPhone") || d.DeviceType == DeviceType.Phone);

                        if (targetDevice != null)
                        {
                            targetDevice.Connect();
                            targetDevice.DownloadFile(realPath, finalDestPath);
                        }
                        else return new TransferResult { IsSuccessful = false, Status = "FAIL" };
                    }
                    else File.Copy(sourcePath, finalDestPath, true);

                    return new TransferResult { IsSuccessful = true, Status = status };
                }
                catch (Exception ex) { return new TransferResult { IsSuccessful = false, ErrorMessage = ex.Message, Status = "FAIL" }; }
                finally { if (targetDevice != null && targetDevice.IsConnected) targetDevice.Disconnect(); }
            });
        }
    }
}
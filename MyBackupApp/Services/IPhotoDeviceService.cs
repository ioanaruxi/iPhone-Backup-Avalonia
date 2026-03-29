using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MyBackupApp.Models;

namespace MyBackupApp.Services
{
    ///raporta rezultatul și progresul unei operațiuni de copiere.
    public class TransferResult
    { 
        public bool IsSuccessful { get; set; }
        public string ErrorMessage { get; set; }
        public string Status { get; set; } = "SUCCESS"; // Valori: SUCCESS, SKIPPED, RENAMED, FAIL
    }
    /// Contractul (interfața) pentru orice serviciu care interacționează cu un dispozitiv foto extern.
    public interface IPhotoDeviceService /// USB ul?
    {
        Task<IEnumerable<FolderItem>> GetFoldersAsync(Action<string> progressCallback);

        /// Listează toate fișierele foto de pe dispozitivul sursă. 
        /// <returns>O colecție de obiecte PhotoItem.</returns>
        Task<IEnumerable<PhotoItem>> GetImagesFromSelectedFoldersAsync(List<string> selectedFolderPaths, Action<int, string, PhotoItem?> progressCallback);
       
        /// Copiază un singur fișier de la sursă la destinație.

        /// <param name="sourcePath">Calea fișierului pe dispozitivul sursă.</param>
        /// <param name="destinationPath">Calea completă (inclusiv nume fișier) pe destinație.</param>

        /// <returns>Un obiect TransferResult care indică succesul/eșecul.</returns>
        Task<TransferResult> CopyFileAsync(string sourcePath, string destinationPath);
    }
}

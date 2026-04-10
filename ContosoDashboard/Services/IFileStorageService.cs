using System.IO;
using System.Threading.Tasks;

namespace ContosoDashboard.Services {
    public interface IFileStorageService
    {
        Task<string> SaveFileAsync(Stream fileStream, string fileName, int userId, int? projectId = null);
        Task<Stream?> GetFileAsync(string relativePath);
        Task DeleteFileAsync(string relativePath);
    }
}

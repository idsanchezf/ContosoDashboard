using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace ContosoDashboard.Services {
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly string _basePath;

        public LocalFileStorageService(IConfiguration configuration)
        {
            // Use %LOCALAPPDATA%/ContosoDashboard/uploads as base path
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _basePath = Path.Combine(localAppData, "ContosoDashboard", "uploads");
        }

        public async Task<string> SaveFileAsync(Stream fileStream, string fileName, int userId, int? projectId = null)
        {
            var guid = Guid.NewGuid().ToString();
            var ext = Path.GetExtension(fileName);
            var safeFileName = guid + ext;
            var userFolder = userId.ToString();
            var projectFolder = projectId?.ToString() ?? "personal";
            var relativePath = Path.Combine(userFolder, projectFolder, safeFileName);
            var fullPath = Path.Combine(_basePath, relativePath);

            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            using (var output = File.Create(fullPath))
            {
                await fileStream.CopyToAsync(output);
            }
            return relativePath.Replace("\\", "/");
        }

        public async Task<Stream?> GetFileAsync(string relativePath)
        {
            var fullPath = Path.Combine(_basePath, relativePath.Replace("/", Path.DirectorySeparatorChar.ToString()));
            if (!File.Exists(fullPath)) return null;
            return await Task.FromResult(File.OpenRead(fullPath));
        }

        public async Task DeleteFileAsync(string relativePath)
        {
            var fullPath = Path.Combine(_basePath, relativePath.Replace("/", Path.DirectorySeparatorChar.ToString()));
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
            await Task.CompletedTask;
        }
    }
}

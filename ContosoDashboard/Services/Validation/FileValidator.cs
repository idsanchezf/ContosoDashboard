using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ContosoDashboard.Services.Validation
{
    public static class FileValidator
    {
        private static readonly HashSet<string> AllowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".docx", ".xlsx", ".pptx", ".txt", ".png", ".jpg", ".jpeg", ".gif"
        };
        public const long MaxFileSizeBytes = 25 * 1024 * 1024; // 25 MB

        public static bool IsExtensionAllowed(string fileName)
        {
            var ext = Path.GetExtension(fileName);
            return AllowedExtensions.Contains(ext);
        }

        public static bool IsFileSizeAllowed(long fileSize)
        {
            return fileSize > 0 && fileSize <= MaxFileSizeBytes;
        }
    }
}

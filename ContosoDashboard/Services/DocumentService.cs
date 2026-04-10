using System;
using System.IO;
using System.Threading.Tasks;
using ContosoDashboard.Data;
using ContosoDashboard.Models;
using ContosoDashboard.Models.ViewModels;
using ContosoDashboard.Services.Validation;

namespace ContosoDashboard.Services {
    public interface IDocumentService
    {
        Task<Document> UploadAsync(Stream fileStream, string fileName, string title, string category, int uploaderId, int? projectId = null, string? description = null, string? tags = null);
        Task<DocumentSearchResult> SearchAsync(DocumentSearchRequest request);
        Task<Document> ReplaceAsync(int documentId, Stream fileStream, string fileName, string title, string category, int userId, string? description = null, string? tags = null);
        Task DeleteAsync(int documentId, int userId);
        Task<DocumentShare> ShareAsync(int documentId, int? sharedWithUserId, int? sharedWithTeamId, int sharedByUserId);
    }

    public class DocumentService : IDocumentService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IFileStorageService _fileStorage;
        private readonly INotificationService _notificationService;

        public DocumentService(IDocumentRepository documentRepository, IFileStorageService fileStorage, INotificationService notificationService)
        {
            _documentRepository = documentRepository;
            _fileStorage = fileStorage;
            _notificationService = notificationService;
        }

        public async Task<Document> UploadAsync(Stream fileStream, string fileName, string title, string category, int uploaderId, int? projectId = null, string? description = null, string? tags = null)
        {
            // Validate extension
            if (!FileValidator.IsExtensionAllowed(fileName))
                throw new InvalidOperationException("File extension not allowed.");

            // Validate file size
            if (!FileValidator.IsFileSizeAllowed(fileStream.Length))
                throw new InvalidOperationException("File size exceeds limit.");

            // Save file
            string relativePath = await _fileStorage.SaveFileAsync(fileStream, fileName, uploaderId, projectId);

            // Prepare Document entity
            var doc = new Document
            {
                Title = title,
                Description = description,
                Category = category,
                Tags = tags,
                UploaderId = uploaderId,
                UploadDateTime = DateTime.UtcNow,
                FileSize = fileStream.Length,
                ContentType = GetContentType(fileName),
                FilePath = relativePath,
                AssociatedProjectId = projectId
            };

            try
            {
                var log = new DocumentActivityLog
                {
                    ActionType = "upload",
                    PerformedByUserId = uploaderId,
                    PerformedAt = DateTime.UtcNow,
                    Metadata = "{\"scan\":\"simulated\"}"
                };

                await _documentRepository.AddDocumentAsync(doc, log);
            }
            catch
            {
                await _fileStorage.DeleteFileAsync(relativePath);
                throw;
            }

            return doc;
        }

        public async Task<DocumentSearchResult> SearchAsync(DocumentSearchRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            return await _documentRepository.SearchDocumentsAsync(request);
        }

        public async Task<Document> ReplaceAsync(int documentId, Stream fileStream, string fileName, string title, string category, int userId, string? description = null, string? tags = null)
        {
            // Validate extension
            if (!FileValidator.IsExtensionAllowed(fileName))
                throw new InvalidOperationException("File extension not allowed.");

            // Validate file size
            if (!FileValidator.IsFileSizeAllowed(fileStream.Length))
                throw new InvalidOperationException("File size exceeds limit.");

            // Get existing document
            var existingDoc = await _documentRepository.GetDocumentByIdAsync(documentId);
            if (existingDoc == null)
                throw new InvalidOperationException("Document not found.");

            // Check permissions (owner or project manager)
            if (existingDoc.UploaderId != userId)
            {
                // Check if user is project manager for associated project
                if (existingDoc.AssociatedProjectId.HasValue)
                {
                    var project = await _documentRepository.GetProjectByIdAsync(existingDoc.AssociatedProjectId.Value);
                    if (project?.ProjectManagerId != userId)
                        throw new UnauthorizedAccessException("Not authorized to replace this document.");
                }
                else
                {
                    throw new UnauthorizedAccessException("Not authorized to replace this document.");
                }
            }

            // Save new file
            string newRelativePath = await _fileStorage.SaveFileAsync(fileStream, fileName, existingDoc.UploaderId, existingDoc.AssociatedProjectId);

            // Update document metadata
            existingDoc.Title = title;
            existingDoc.Description = description;
            existingDoc.Category = category;
            existingDoc.Tags = tags;
            existingDoc.FileSize = fileStream.Length;
            existingDoc.ContentType = GetContentType(fileName);
            existingDoc.FilePath = newRelativePath;
            existingDoc.UploadDateTime = DateTime.UtcNow;

            try
            {
                var log = new DocumentActivityLog
                {
                    DocumentId = documentId,
                    ActionType = "replace",
                    PerformedByUserId = userId,
                    PerformedAt = DateTime.UtcNow,
                    Metadata = "{\"oldPath\":\"" + existingDoc.FilePath + "\"}"
                };

                await _documentRepository.UpdateDocumentAsync(existingDoc, log);

                // Delete old file after successful update
                await _fileStorage.DeleteFileAsync(existingDoc.FilePath);
            }
            catch
            {
                // Cleanup new file on failure
                await _fileStorage.DeleteFileAsync(newRelativePath);
                throw;
            }

            return existingDoc;
        }

        public async Task DeleteAsync(int documentId, int userId)
        {
            // Get existing document
            var existingDoc = await _documentRepository.GetDocumentByIdAsync(documentId);
            if (existingDoc == null)
                throw new InvalidOperationException("Document not found.");

            // Check permissions (owner or project manager)
            if (existingDoc.UploaderId != userId)
            {
                // Check if user is project manager for associated project
                if (existingDoc.AssociatedProjectId.HasValue)
                {
                    var project = await _documentRepository.GetProjectByIdAsync(existingDoc.AssociatedProjectId.Value);
                    if (project?.ProjectManagerId != userId)
                        throw new UnauthorizedAccessException("Not authorized to delete this document.");
                }
                else
                {
                    throw new UnauthorizedAccessException("Not authorized to delete this document.");
                }
            }

            // Log deletion
            var log = new DocumentActivityLog
            {
                DocumentId = documentId,
                ActionType = "delete",
                PerformedByUserId = userId,
                PerformedAt = DateTime.UtcNow,
                Metadata = "{\"filePath\":\"" + existingDoc.FilePath + "\"}"
            };

            // Delete from DB and file
            await _documentRepository.DeleteDocumentAsync(existingDoc, log);
            await _fileStorage.DeleteFileAsync(existingDoc.FilePath);
        }

        public async Task<DocumentShare> ShareAsync(int documentId, int? sharedWithUserId, int? sharedWithTeamId, int sharedByUserId)
        {
            // Get existing document
            var existingDoc = await _documentRepository.GetDocumentByIdAsync(documentId);
            if (existingDoc == null)
                throw new InvalidOperationException("Document not found.");

            // Check permissions (owner or project manager)
            if (existingDoc.UploaderId != sharedByUserId)
            {
                // Check if user is project manager for associated project
                if (existingDoc.AssociatedProjectId.HasValue)
                {
                    var project = await _documentRepository.GetProjectByIdAsync(existingDoc.AssociatedProjectId.Value);
                    if (project?.ProjectManagerId != sharedByUserId)
                        throw new UnauthorizedAccessException("Not authorized to share this document.");
                }
                else
                {
                    throw new UnauthorizedAccessException("Not authorized to share this document.");
                }
            }

            // Create share record
            var share = await _documentRepository.ShareDocumentAsync(documentId, sharedWithUserId, sharedWithTeamId, sharedByUserId);

            // Log the share activity
            var log = new DocumentActivityLog
            {
                DocumentId = documentId,
                ActionType = "share",
                PerformedByUserId = sharedByUserId,
                PerformedAt = DateTime.UtcNow,
                Metadata = $"{{\"sharedWithUserId\":{sharedWithUserId},\"sharedWithTeamId\":{sharedWithTeamId}}}"
            };

            await _documentRepository.AddActivityLogAsync(log);

            // Send notification to recipient(s)
            if (sharedWithUserId.HasValue)
            {
                await _notificationService.CreateNotificationAsync(new Notification
                {
                    UserId = sharedWithUserId.Value,
                    Title = "A document was shared with you",
                    Message = $"Document '{existingDoc.Title}' was shared with you.",
                    Type = NotificationType.DocumentShared,
                    Priority = NotificationPriority.Informational
                });
            }
            // (Optional) Add team notification logic here if needed

            return share;
        }

        private string GetContentType(string fileName)
        {
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            return ext switch
            {
                ".pdf" => "application/pdf",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
                ".txt" => "text/plain",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                _ => "application/octet-stream"
            };
        }
    }
}

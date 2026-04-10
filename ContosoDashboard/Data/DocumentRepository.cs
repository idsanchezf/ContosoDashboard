using System;
using System.Linq;
using System.Threading.Tasks;
using ContosoDashboard.Models;
using ContosoDashboard.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ContosoDashboard.Data
{
    public interface IDocumentRepository
    {
        Task<Document> AddDocumentAsync(Document document, DocumentActivityLog activityLog);
        Task<DocumentSearchResult> SearchDocumentsAsync(DocumentSearchRequest request);
        Task<Document?> GetDocumentByIdAsync(int documentId);
        Task<Project?> GetProjectByIdAsync(int projectId);
        Task UpdateDocumentAsync(Document document, DocumentActivityLog activityLog);
        Task DeleteDocumentAsync(Document document, DocumentActivityLog activityLog);
        Task<DocumentShare> ShareDocumentAsync(int documentId, int? sharedWithUserId, int? sharedWithTeamId, int sharedByUserId);
        Task AddActivityLogAsync(DocumentActivityLog activityLog);
    }

    public class DocumentRepository : IDocumentRepository
    {
        private readonly ApplicationDbContext _db;

        public DocumentRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<Document> AddDocumentAsync(Document document, DocumentActivityLog activityLog)
        {
            IDbContextTransaction? transaction = null;

            try
            {
                transaction = await TryBeginTransactionAsync();

                _db.Documents.Add(document);
                await _db.SaveChangesAsync();

                activityLog.DocumentId = document.DocumentId;
                _db.DocumentActivityLogs.Add(activityLog);
                await _db.SaveChangesAsync();

                if (transaction is not null)
                {
                    await transaction.CommitAsync();
                }

                return document;
            }
            catch
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                throw;
            }
        }

        public async Task<DocumentSearchResult> SearchDocumentsAsync(DocumentSearchRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }


            var query = _db.Documents
                .Include(d => d.Uploader)
                .Include(d => d.AssociatedProject)
                .AsQueryable();

            if (request.SharedWithUserId.HasValue)
            {
                // Only show documents shared with this user (or owned by them)
                var userId = request.SharedWithUserId.Value;
                query = query.Where(d =>
                    d.UploaderId == userId ||
                    _db.DocumentShares.Any(ds => ds.DocumentId == d.DocumentId && ds.SharedWithUserId == userId)
                );
            }

            if (!string.IsNullOrWhiteSpace(request.SearchText))
            {
                var search = request.SearchText.Trim().ToLowerInvariant();
                query = query.Where(d =>
                    d.Title.ToLower().Contains(search) ||
                    (d.Description != null && d.Description.ToLower().Contains(search)) ||
                    (d.Tags != null && d.Tags.ToLower().Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(request.Category))
            {
                query = query.Where(d => d.Category == request.Category);
            }

            if (request.ProjectId.HasValue)
            {
                query = query.Where(d => d.AssociatedProjectId == request.ProjectId.Value);
            }

            query = request.SortBy switch
            {
                "Title" => request.Ascending ? query.OrderBy(d => d.Title) : query.OrderByDescending(d => d.Title),
                "Category" => request.Ascending ? query.OrderBy(d => d.Category) : query.OrderByDescending(d => d.Category),
                _ => request.Ascending ? query.OrderBy(d => d.UploadDateTime) : query.OrderByDescending(d => d.UploadDateTime),
            };

            var totalCount = await query.CountAsync();
            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 5, 100);

            var documents = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new DocumentSearchResult
            {
                Documents = documents,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<Document?> GetDocumentByIdAsync(int documentId)
        {
            return await _db.Documents
                .Include(d => d.AssociatedProject)
                .FirstOrDefaultAsync(d => d.DocumentId == documentId);
        }

        public async Task<Project?> GetProjectByIdAsync(int projectId)
        {
            return await _db.Projects.FindAsync(projectId);
        }

        public async Task UpdateDocumentAsync(Document document, DocumentActivityLog activityLog)
        {
            IDbContextTransaction? transaction = null;

            try
            {
                transaction = await TryBeginTransactionAsync();

                _db.Documents.Update(document);
                await _db.SaveChangesAsync();

                activityLog.DocumentId = document.DocumentId;
                _db.DocumentActivityLogs.Add(activityLog);
                await _db.SaveChangesAsync();

                if (transaction is not null)
                {
                    await transaction.CommitAsync();
                }
            }
            catch
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                throw;
            }
        }

        public async Task DeleteDocumentAsync(Document document, DocumentActivityLog activityLog)
        {
            IDbContextTransaction? transaction = null;

            try
            {
                transaction = await TryBeginTransactionAsync();

                _db.Documents.Remove(document);
                await _db.SaveChangesAsync();

                activityLog.DocumentId = document.DocumentId;
                _db.DocumentActivityLogs.Add(activityLog);
                await _db.SaveChangesAsync();

                if (transaction is not null)
                {
                    await transaction.CommitAsync();
                }
            }
            catch
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                throw;
            }
        }

        public async Task<DocumentShare> ShareDocumentAsync(int documentId, int? sharedWithUserId, int? sharedWithTeamId, int sharedByUserId)
        {
            // Validate that document exists
            var document = await _db.Documents.FindAsync(documentId);
            if (document == null)
            {
                throw new InvalidOperationException("Document not found.");
            }

            // Validate that either user or team is specified, but not both
            if (sharedWithUserId.HasValue && sharedWithTeamId.HasValue)
            {
                throw new InvalidOperationException("Cannot share with both user and team.");
            }

            if (!sharedWithUserId.HasValue && !sharedWithTeamId.HasValue)
            {
                throw new InvalidOperationException("Must specify either user or team to share with.");
            }

            // Check if already shared (prevent duplicates)
            var existingShare = await _db.DocumentShares
                .FirstOrDefaultAsync(ds => ds.DocumentId == documentId &&
                                         ds.SharedWithUserId == sharedWithUserId &&
                                         ds.SharedWithTeamId == sharedWithTeamId);

            if (existingShare != null)
            {
                throw new InvalidOperationException("Document is already shared with this recipient.");
            }

            var share = new DocumentShare
            {
                DocumentId = documentId,
                SharedWithUserId = sharedWithUserId,
                SharedWithTeamId = sharedWithTeamId,
                SharedByUserId = sharedByUserId,
                SharedDateTime = DateTime.UtcNow
            };

            _db.DocumentShares.Add(share);
            await _db.SaveChangesAsync();

            return share;
        }

        public async Task AddActivityLogAsync(DocumentActivityLog activityLog)
        {
            _db.DocumentActivityLogs.Add(activityLog);
            await _db.SaveChangesAsync();
        }

        private async Task<IDbContextTransaction?> TryBeginTransactionAsync()
        {
            try
            {
                return await _db.Database.BeginTransactionAsync();
            }
            catch (InvalidOperationException)
            {
                // InMemory provider does not support transactions, so fallback to save changes without them.
                return null;
            }
        }
    }
}

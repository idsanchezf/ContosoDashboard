using System.Security.Claims;
using ContosoDashboard.Data;
using ContosoDashboard.Models;
using ContosoDashboard.Services;
using ContosoDashboard.Services.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContosoDashboard.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/documents")]
    public class DocumentsController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IDocumentService _documentService;
        private readonly IFileStorageService _fileStorage;

        public DocumentsController(ApplicationDbContext db, IDocumentService documentService, IFileStorageService fileStorage)
        {
            _db = db;
            _documentService = documentService;
            _fileStorage = fileStorage;
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            return userIdClaim != null && int.TryParse(userIdClaim.Value, out var id) ? id : 0;
        }

        private async Task<bool> CanAccessDocumentAsync(int documentId, int userId)
        {
            var document = await _db.Documents
                .Include(d => d.AssociatedProject)
                .ThenInclude(p => p.ProjectMembers)
                .FirstOrDefaultAsync(d => d.DocumentId == documentId);

            if (document == null) return false;

            // Owner can access
            if (document.UploaderId == userId) return true;

            // If associated with project, check if user is project manager or member
            if (document.AssociatedProjectId.HasValue)
            {
                var project = document.AssociatedProject;
                if (project.ProjectManagerId == userId) return true;
                if (project.ProjectMembers.Any(pm => pm.UserId == userId)) return true;
            }

            return false;
        }

        [HttpGet("{id}/preview")]
        public async Task<IActionResult> Preview(int id)
        {
            var userId = GetCurrentUserId();
            if (!await CanAccessDocumentAsync(id, userId))
                return Forbid();

            var document = await _db.Documents.FindAsync(id);
            if (document == null) return NotFound();

            var stream = await _fileStorage.GetFileAsync(document.FilePath);
            if (stream == null) return NotFound();

            return File(stream, document.ContentType, document.Title);
        }

        [HttpPut("{id}/replace")]
        public async Task<IActionResult> Replace(int id, IFormFile file, string title, string category, string? description = null, string? tags = null)
        {
            var userId = GetCurrentUserId();
            if (!await CanAccessDocumentAsync(id, userId))
                return Forbid();

            if (file == null || file.Length == 0)
                return BadRequest("No file provided");

            // Validate file
            if (!FileValidator.IsExtensionAllowed(file.FileName))
                return BadRequest("File extension not allowed");

            if (!FileValidator.IsFileSizeAllowed(file.Length))
                return BadRequest("File size exceeds limit");

            try
            {
                using var stream = file.OpenReadStream();
                var newDocument = await _documentService.ReplaceAsync(id, stream, file.FileName, title, category, userId, description, tags);
                return Ok(new { documentId = newDocument.DocumentId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();
            if (!await CanAccessDocumentAsync(id, userId))
                return Forbid();

            try
            {
                await _documentService.DeleteAsync(id, userId);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("{id}/share")]
        public async Task<IActionResult> Share(int id, [FromBody] ShareRequest request)
        {
            var userId = GetCurrentUserId();
            if (!await CanAccessDocumentAsync(id, userId))
                return Forbid();

            if ((request.SharedWithUserId == null && request.SharedWithTeamId == null) ||
                (request.SharedWithUserId != null && request.SharedWithTeamId != null))
            {
                return BadRequest("Specify either SharedWithUserId or SharedWithTeamId, not both.");
            }

            try
            {
                var share = await _documentService.ShareAsync(id, request.SharedWithUserId, request.SharedWithTeamId, userId);
                return Ok(share);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        public class ShareRequest
        {
            public int? SharedWithUserId { get; set; }
            public int? SharedWithTeamId { get; set; }
        }
    }
}

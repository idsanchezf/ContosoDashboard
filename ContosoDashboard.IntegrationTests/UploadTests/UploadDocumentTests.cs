using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;
using Moq;
using ContosoDashboard.Services;
using ContosoDashboard.Models;
using ContosoDashboard.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;

namespace ContosoDashboard.IntegrationTests.UploadTests
{
    public class UploadDocumentTests : IDisposable
    {
        private readonly ServiceProvider _serviceProvider;
        private readonly ApplicationDbContext _dbContext;
        private readonly Mock<IFileStorageService> _mockFileStorage;
        private readonly IDocumentService _documentService;

        public UploadDocumentTests()
        {
            // Setup in-memory database
            var services = new ServiceCollection();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid()));

            // Mock file storage
            _mockFileStorage = new Mock<IFileStorageService>();
            _mockFileStorage.Setup(x => x.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>()))
                .ReturnsAsync((Stream stream, string fileName, int userId, int? projectId) =>
                {
                    var guid = Guid.NewGuid().ToString();
                    var ext = Path.GetExtension(fileName);
                    return $"{userId}/personal/{guid}{ext}";
                });

            services.AddScoped(_ => _mockFileStorage.Object);
            services.AddScoped<IDocumentRepository, DocumentRepository>();
            services.AddScoped<IDocumentService, DocumentService>();

            _serviceProvider = services.BuildServiceProvider();

            // Get DB context
            _dbContext = _serviceProvider.GetRequiredService<ApplicationDbContext>();
            _dbContext.Database.EnsureCreated();

            // Get document service
            _documentService = _serviceProvider.GetRequiredService<IDocumentService>();

            // Seed test data
            SeedTestData();
        }

        private void SeedTestData()
        {
            // Add test user
            var user = new User
            {
                UserId = 1001,
                Email = "test@example.com",
                DisplayName = "Test User",
                Role = UserRole.Employee
            };
            _dbContext.Users.Add(user);

            // Add test project
            var project = new Project
            {
                ProjectId = 2001,
                Name = "Test Project",
                Description = "A test project",
                ProjectManager = user
            };
            _dbContext.Projects.Add(project);

            _dbContext.SaveChanges();
        }

        #region Basic Upload Tests

        [Fact]
        public async Task UploadAsync_CreatesDocumentInDatabase()
        {
            // Arrange
            var stream = new MemoryStream(new byte[5000]);
            const string fileName = "test.pdf";
            const string title = "Test Document";
            const string category = "Testing";
            const int uploaderId = 1001;

            // Act
            var result = await _documentService.UploadAsync(stream, fileName, title, category, uploaderId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(title, result.Title);
            Assert.Equal(category, result.Category);
            Assert.Equal(uploaderId, result.UploaderId);

            // Verify it's in the database
            var dbDocument = _dbContext.Documents.FirstOrDefault(d => d.DocumentId == result.DocumentId);
            Assert.NotNull(dbDocument);
            Assert.Equal(title, dbDocument.Title);
        }

        [Fact]
        public async Task UploadAsync_CreatesActivityLog()
        {
            // Arrange
            var stream = new MemoryStream(new byte[5000]);
            const string fileName = "test.pdf";
            const int uploaderId = 1001;

            // Act
            var document = await _documentService.UploadAsync(stream, fileName, "title", "cat", uploaderId);

            // Assert
            var activityLog = _dbContext.DocumentActivityLogs.FirstOrDefault(
                a => a.DocumentId == document.DocumentId && a.ActionType == "upload");
            Assert.NotNull(activityLog);
            Assert.Equal(uploaderId, activityLog.PerformedByUserId);
            Assert.Contains("simulated", activityLog.Metadata);
        }

        [Fact]
        public async Task UploadAsync_CallsFileStorageService()
        {
            // Arrange
            var stream = new MemoryStream(new byte[5000]);
            const string fileName = "test.pdf";

            // Act
            await _documentService.UploadAsync(stream, fileName, "title", "cat", 1);

            // Assert
            _mockFileStorage.Verify(
                x => x.SaveFileAsync(It.IsAny<Stream>(), fileName, It.IsAny<int>(), It.IsAny<int?>()), 
                Times.Once);
        }

        #endregion

        #region End-to-End Upload Flow Tests

        [Fact]
        public async Task UploadAsync_FullWorkflow_WithProjectAssociation()
        {
            // Arrange
            var stream = new MemoryStream(new byte[10 * 1024 * 1024]); // 10MB
            const string fileName = "project-spec.pdf";
            const string title = "Project Specification";
            const string category = "Specification";
            const string description = "Detailed project specification";
            const string tags = "q1-2026,project-x";
            const int uploaderId = 1001;
            const int projectId = 2001;

            // Act
            var result = await _documentService.UploadAsync(
                stream, fileName, title, category, uploaderId, projectId, description, tags);

            // Assert - Verify all metadata
            Assert.NotNull(result);
            Assert.Equal(title, result.Title);
            Assert.Equal(category, result.Category);
            Assert.Equal(description, result.Description);
            Assert.Equal(tags, result.Tags);
            Assert.Equal(uploaderId, result.UploaderId);
            Assert.Equal(projectId, result.AssociatedProjectId);
            Assert.Equal(10 * 1024 * 1024, result.FileSize);
            Assert.NotEmpty(result.FilePath);
            
            // Verify DB persistence
            var dbDoc = _dbContext.Documents.FirstOrDefault(d => d.DocumentId == result.DocumentId);
            Assert.NotNull(dbDoc);
            Assert.Equal(title, dbDoc.Title);
            Assert.Equal(projectId, dbDoc.AssociatedProjectId);

            // Verify activity log
            var log = _dbContext.DocumentActivityLogs.FirstOrDefault(
                a => a.DocumentId == result.DocumentId && a.ActionType == "upload");
            Assert.NotNull(log);
        }

        [Fact]
        public async Task UploadAsync_WithoutProjectAssociation()
        {
            // Arrange
            var stream = new MemoryStream(new byte[5000]);
            const string fileName = "personal-notes.docx";
            const string title = "Personal Notes";
            const int uploaderId = 1001;

            // Act
            var result = await _documentService.UploadAsync(
                stream, fileName, title, "Other", uploaderId, null);

            // Assert
            Assert.NotNull(result);
            Assert.Null(result.AssociatedProjectId);

            // Verify in DB
            var dbDoc = _dbContext.Documents.FirstOrDefault(d => d.DocumentId == result.DocumentId);
            Assert.NotNull(dbDoc);
            Assert.Null(dbDoc.AssociatedProjectId);
        }

        [Fact]
        public async Task UploadAsync_WithAllImageTypes()
        {
            // Test uploading various image types
            var imageFileNames = new[] { "image.png", "photo.jpg", "photo.jpeg", "graphic.gif" };

            foreach (var fileName in imageFileNames)
            {
                // Arrange
                var stream = new MemoryStream(new byte[2 * 1024 * 1024]); // 2MB

                // Act
                var result = await _documentService.UploadAsync(stream, fileName, $"Title_{fileName}", "Other", 1);

                // Assert
                Assert.NotNull(result);
                Assert.NotEmpty(result.ContentType);
                Assert.True(result.ContentType.StartsWith("image/"));
            }
        }

        [Fact]
        public async Task UploadAsync_AllowsTextFile()
        {
            // Arrange
            var stream = new MemoryStream(new byte[1000]);
            const string fileName = "notes.txt";

            // Act
            var result = await _documentService.UploadAsync(stream, fileName, "Notes", "Training", 1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("text/plain", result.ContentType);
            Assert.EndsWith(".txt", result.FilePath);
        }

        #endregion

        #region Error Handling Tests

        [Fact]
        public async Task UploadAsync_InvalidExtension_ThrowsException()
        {
            // Arrange
            var stream = new MemoryStream(new byte[5000]);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _documentService.UploadAsync(stream, "malware.exe", "title", "cat", 1));
            
            Assert.Contains("extension", ex.Message.ToLower());
        }

        [Fact]
        public async Task UploadAsync_FileTooLarge_ThrowsException()
        {
            // Arrange
            var stream = new MemoryStream(new byte[30 * 1024 * 1024]); // 30MB

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _documentService.UploadAsync(stream, "large.pdf", "title", "cat", 1));
            
            Assert.Contains("size", ex.Message.ToLower());
        }

        [Fact]
        public async Task UploadAsync_EmptyFile_ThrowsException()
        {
            // Arrange
            var stream = new MemoryStream(new byte[0]); // Empty

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _documentService.UploadAsync(stream, "empty.pdf", "title", "cat", 1));
            
            Assert.Contains("size", ex.Message.ToLower());
        }

        #endregion

        #region Data Consistency Tests

        [Fact]
        public async Task UploadAsync_MultipleDocuments_AllPersisted()
        {
            // Arrange
            var fileNames = new[] { "doc1.pdf", "doc2.docx", "doc3.xlsx" };
            const string category = "Testing";

            // Act
            var results = new System.Collections.Generic.List<Document>();
            foreach (var fileName in fileNames)
            {
                var stream = new MemoryStream(new byte[3000]);
                var result = await _documentService.UploadAsync(stream, fileName, $"Title_{fileName}", category, 1);
                results.Add(result);
            }

            // Assert
            Assert.Equal(3, results.Count);

            // Verify all are in database
            var dbCount = _dbContext.Documents.Count();
            Assert.Equal(3, dbCount);

            // Verify all have unique IDs
            var uniqueIds = results.Select(r => r.DocumentId).Distinct().Count();
            Assert.Equal(3, uniqueIds);
        }

        [Fact]
        public async Task UploadAsync_TimestampRecorded()
        {
            // Arrange
            var beforeUpload = DateTime.UtcNow;
            var stream = new MemoryStream(new byte[5000]);

            // Act
            var result = await _documentService.UploadAsync(stream, "test.pdf", "title", "cat", 1);
            var afterUpload = DateTime.UtcNow;

            // Assert
            Assert.NotNull(result.UploadDateTime);
            Assert.True(result.UploadDateTime >= beforeUpload);
            Assert.True(result.UploadDateTime <= afterUpload);
        }

        #endregion

        public void Dispose()
        {
            _dbContext?.Dispose();
            _serviceProvider?.Dispose();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ContosoDashboard.Data;
using ContosoDashboard.Models;
using ContosoDashboard.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace ContosoDashboard.IntegrationTests
{
    public class ReplaceDeleteTests : IDisposable
    {
        private readonly ServiceProvider _serviceProvider;
        private readonly ApplicationDbContext _dbContext;
        private readonly IDocumentService _documentService;

        public ReplaceDeleteTests()
        {
            var services = new ServiceCollection();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("ReplaceDeleteTestDb_" + Guid.NewGuid()));

            var mockFileStorage = new Mock<IFileStorageService>();
            mockFileStorage.Setup(x => x.SaveFileAsync(It.IsAny<System.IO.Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>()))
                .ReturnsAsync("new/path.pdf");
            mockFileStorage.Setup(x => x.DeleteFileAsync(It.IsAny<string>()))
                .Returns(Task.CompletedTask);
            mockFileStorage.Setup(x => x.GetFileAsync(It.IsAny<string>()))
                .ReturnsAsync((System.IO.Stream?)null);

            services.AddScoped(_ => mockFileStorage.Object);
            services.AddScoped<IDocumentRepository, DocumentRepository>();
            services.AddScoped<IDocumentService, DocumentService>();

            _serviceProvider = services.BuildServiceProvider();
            _dbContext = _serviceProvider.GetRequiredService<ApplicationDbContext>();
            _dbContext.Database.EnsureCreated();
            _documentService = _serviceProvider.GetRequiredService<IDocumentService>();

            SeedDocuments();
        }

        private void SeedDocuments()
        {
            var user = new User { UserId = 100, Email = "user@example.com", DisplayName = "Test User", Role = UserRole.Employee };
            var project = new Project { ProjectId = 200, Name = "Test Project", ProjectManagerId = 100, CreatedDate = DateTime.UtcNow, UpdatedDate = DateTime.UtcNow, Status = ProjectStatus.Active };

            _dbContext.Users.Add(user);
            _dbContext.Projects.Add(project);
            _dbContext.SaveChanges();

            var document = new Document
            {
                Title = "Test Document",
                Description = "Original document",
                Category = "Testing",
                Tags = "original",
                UploaderId = 100,
                UploadDateTime = DateTime.UtcNow.AddDays(-1),
                FileSize = 1000,
                ContentType = "application/pdf",
                FilePath = "100/personal/original.pdf",
                AssociatedProjectId = 200
            };

            _dbContext.Documents.Add(document);
            _dbContext.SaveChanges();
        }

        [Fact]
        public async Task ReplaceAsync_UpdatesDocumentMetadata()
        {
            var document = _dbContext.Documents.First();
            var stream = new System.IO.MemoryStream(new byte[2000]);

            var result = await _documentService.ReplaceAsync(
                document.DocumentId,
                stream,
                "new.pdf",
                "Updated Title",
                "Specification",
                100,
                "Updated description",
                "updated,tag"
            );

            Assert.Equal("Updated Title", result.Title);
            Assert.Equal("Specification", result.Category);
            Assert.Equal("Updated description", result.Description);
            Assert.Equal("updated,tag", result.Tags);
            Assert.Equal(2000, result.FileSize);
        }

        [Fact]
        public async Task ReplaceAsync_CreatesActivityLog()
        {
            var document = _dbContext.Documents.First();
            var stream = new System.IO.MemoryStream(new byte[1000]);

            await _documentService.ReplaceAsync(document.DocumentId, stream, "new.pdf", "Title", "Cat", 100);

            var log = _dbContext.DocumentActivityLogs.FirstOrDefault(
                a => a.DocumentId == document.DocumentId && a.ActionType == "replace");
            Assert.NotNull(log);
            Assert.Equal(100, log.PerformedByUserId);
        }

        [Fact]
        public async Task DeleteAsync_RemovesDocumentFromDatabase()
        {
            var document = _dbContext.Documents.First();
            var documentId = document.DocumentId;

            await _documentService.DeleteAsync(documentId, 100);

            var deletedDoc = _dbContext.Documents.Find(documentId);
            Assert.Null(deletedDoc);
        }

        [Fact]
        public async Task DeleteAsync_CreatesActivityLog()
        {
            var document = _dbContext.Documents.First();
            var documentId = document.DocumentId;

            await _documentService.DeleteAsync(documentId, 100);

            var log = _dbContext.DocumentActivityLogs.FirstOrDefault(
                a => a.DocumentId == documentId && a.ActionType == "delete");
            Assert.NotNull(log);
            Assert.Equal(100, log.PerformedByUserId);
        }

        public void Dispose()
        {
            _dbContext.Database.EnsureDeleted();
            _dbContext.Dispose();
            _serviceProvider.Dispose();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ContosoDashboard.Data;
using ContosoDashboard.Models;
using ContosoDashboard.Models.ViewModels;
using ContosoDashboard.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace ContosoDashboard.IntegrationTests
{
    public class DocumentSearchTests : IDisposable
    {
        private readonly ServiceProvider _serviceProvider;
        private readonly ApplicationDbContext _dbContext;
        private readonly IDocumentService _documentService;

        public DocumentSearchTests()
        {
            var services = new ServiceCollection();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("SearchTestDb_" + Guid.NewGuid()));

            var mockFileStorage = new Mock<IFileStorageService>();
            mockFileStorage.Setup(x => x.SaveFileAsync(It.IsAny<System.IO.Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>()))
                .ReturnsAsync("test/path.pdf");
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
            var projectA = new Project { ProjectId = 200, Name = "Project A", ProjectManagerId = 100, CreatedDate = DateTime.UtcNow, UpdatedDate = DateTime.UtcNow, Status = ProjectStatus.Active };
            var projectB = new Project { ProjectId = 201, Name = "Project B", ProjectManagerId = 100, CreatedDate = DateTime.UtcNow, UpdatedDate = DateTime.UtcNow, Status = ProjectStatus.Active };

            _dbContext.Users.Add(user);
            _dbContext.Projects.AddRange(projectA, projectB);
            _dbContext.SaveChanges();

            var documents = new List<Document>
            {
                new Document
                {
                    Title = "Quarterly Report",
                    Description = "Financial results for Q1",
                    Category = "Specification",
                    Tags = "finance,q1",
                    UploaderId = 100,
                    UploadDateTime = DateTime.UtcNow.AddDays(-2),
                    FileSize = 120_000,
                    ContentType = "application/pdf",
                    FilePath = "100/personal/report.pdf",
                    AssociatedProjectId = 200
                },
                new Document
                {
                    Title = "Design Review",
                    Description = "Design notes and diagrams",
                    Category = "Design",
                    Tags = "architecture,ui",
                    UploaderId = 100,
                    UploadDateTime = DateTime.UtcNow.AddDays(-1),
                    FileSize = 95_000,
                    ContentType = "application/pdf",
                    FilePath = "100/personal/design.pdf",
                    AssociatedProjectId = 201
                },
                new Document
                {
                    Title = "Training Guide",
                    Description = "Onboarding and training content",
                    Category = "Training",
                    Tags = "onboarding,process",
                    UploaderId = 100,
                    UploadDateTime = DateTime.UtcNow,
                    FileSize = 55_000,
                    ContentType = "application/pdf",
                    FilePath = "100/personal/training.pdf",
                    AssociatedProjectId = null
                }
            };

            _dbContext.Documents.AddRange(documents);
            _dbContext.SaveChanges();
        }

        [Fact]
        public async Task SearchAsync_FiltersByTitleAndTags()
        {
            var request = new DocumentSearchRequest
            {
                SearchText = "finance",
                Page = 1,
                PageSize = 10
            };

            var result = await _documentService.SearchAsync(request);

            Assert.Single(result.Documents);
            Assert.Equal("Quarterly Report", result.Documents.First().Title);
            Assert.Equal(1, result.TotalCount);
        }

        [Fact]
        public async Task SearchAsync_FiltersByProjectAndCategory()
        {
            var request = new DocumentSearchRequest
            {
                ProjectId = 200,
                Category = "Specification",
                Page = 1,
                PageSize = 10
            };

            var result = await _documentService.SearchAsync(request);

            Assert.Single(result.Documents);
            Assert.Equal("Quarterly Report", result.Documents.First().Title);
        }

        [Fact]
        public async Task SearchAsync_SortsByTitleAscending()
        {
            var request = new DocumentSearchRequest
            {
                SortBy = "Title",
                Ascending = true,
                Page = 1,
                PageSize = 10
            };

            var result = await _documentService.SearchAsync(request);

            Assert.Equal(3, result.Documents.Count);
            Assert.Equal("Design Review", result.Documents[0].Title);
            Assert.Equal("Quarterly Report", result.Documents[1].Title);
            Assert.Equal("Training Guide", result.Documents[2].Title);
        }

        public void Dispose()
        {
            _dbContext.Database.EnsureDeleted();
            _dbContext.Dispose();
            _serviceProvider.Dispose();
        }
    }
}

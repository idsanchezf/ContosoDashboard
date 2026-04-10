using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ContosoDashboard.Data;
using ContosoDashboard.Models;
using ContosoDashboard.Models.ViewModels;
using ContosoDashboard.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ContosoDashboard.IntegrationTests
{
    public class SharedWithMeFilterTests
    {
        [Fact]
        public async Task SharedWithMe_Filter_ReturnsSharedDocuments()
        {
            // Arrange
            var services = new ServiceCollection();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("SharedWithMeTestDb"));
            services.AddScoped<IDocumentRepository, DocumentRepository>();
            services.AddScoped<IDocumentService, DocumentService>();
            services.AddScoped<IFileStorageService, LocalFileStorageService>();
            services.AddScoped<INotificationService, NotificationService>();
            var provider = services.BuildServiceProvider();
            var db = provider.GetRequiredService<ApplicationDbContext>();
            var service = provider.GetRequiredService<IDocumentService>();

            var user1 = new User { UserId = 1, Email = "owner@example.com", DisplayName = "Owner", Role = UserRole.Employee };
            var user2 = new User { UserId = 2, Email = "recipient@example.com", DisplayName = "Recipient", Role = UserRole.Employee };
            db.Users.AddRange(user1, user2);
            db.SaveChanges();

            var doc = new Document
            {
                Title = "Test Doc",
                Category = "Test",
                UploaderId = 1,
                UploadDateTime = System.DateTime.UtcNow,
                FileSize = 100,
                ContentType = "application/pdf",
                FilePath = "test/path.pdf"
            };
            db.Documents.Add(doc);
            db.SaveChanges();

            db.DocumentShares.Add(new DocumentShare
            {
                DocumentId = doc.DocumentId,
                SharedWithUserId = 2,
                SharedByUserId = 1,
                SharedDateTime = System.DateTime.UtcNow
            });
            db.SaveChanges();

            // Act
            var result = await service.SearchAsync(new DocumentSearchRequest { SharedWithUserId = 2 });

            // Assert
            Assert.Single(result.Documents);
            Assert.Equal(doc.DocumentId, result.Documents[0].DocumentId);
        }
    }
}

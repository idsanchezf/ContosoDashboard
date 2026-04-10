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
using Xunit;

namespace ContosoDashboard.IntegrationTests
{
    public class ShareNotificationTests : IDisposable
    {
        private readonly ServiceProvider _serviceProvider;
        private readonly ApplicationDbContext _dbContext;
        private readonly IDocumentService _documentService;

        public ShareNotificationTests()
        {
            var services = new ServiceCollection();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("ShareNotificationTestDb_" + Guid.NewGuid()));
            services.AddScoped<IDocumentRepository, DocumentRepository>();
            services.AddScoped<IDocumentService, DocumentService>();
            services.AddScoped<IFileStorageService, LocalFileStorageService>();
            services.AddScoped<INotificationService, NotificationService>();

            _serviceProvider = services.BuildServiceProvider();
            _dbContext = _serviceProvider.GetRequiredService<ApplicationDbContext>();
            _dbContext.Database.EnsureCreated();
            _documentService = _serviceProvider.GetRequiredService<IDocumentService>();
        }

        [Fact]
        public async Task ShareDocument_SendsNotificationToRecipient()
        {
            // Arrange
            var user1 = new User { UserId = 1, Email = "owner@example.com", DisplayName = "Owner", Role = UserRole.Employee };
            var user2 = new User { UserId = 2, Email = "recipient@example.com", DisplayName = "Recipient", Role = UserRole.Employee };
            _dbContext.Users.AddRange(user1, user2);
            _dbContext.SaveChanges();

            var doc = new Document
            {
                Title = "Test Doc",
                Category = "Test",
                UploaderId = 1,
                UploadDateTime = DateTime.UtcNow,
                FileSize = 100,
                ContentType = "application/pdf",
                FilePath = "test/path.pdf"
            };
            _dbContext.Documents.Add(doc);
            _dbContext.SaveChanges();

            // Act
            await _documentService.ShareAsync(doc.DocumentId, 2, null, 1);

            // Assert
            var notification = _dbContext.Notifications.FirstOrDefault(n => n.UserId == 2 && n.Type == NotificationType.DocumentShared);
            Assert.NotNull(notification);
            Assert.Contains("shared", notification.Message.ToLower());
        }

        public void Dispose()
        {
            _dbContext.Database.EnsureDeleted();
            _dbContext.Dispose();
        }
    }
}

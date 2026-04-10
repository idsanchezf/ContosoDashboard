using System;
using System.IO;
using System.Threading.Tasks;
using ContosoDashboard.Data;
using ContosoDashboard.Models;
using ContosoDashboard.Services;
using Moq;
using Xunit;

namespace ContosoDashboard.Tests.DocumentServiceTests
{
    public class UploadAsyncTests : IDisposable
    {
        private readonly Mock<IFileStorageService> _mockFileStorage;
        private readonly Mock<IDocumentRepository> _mockDocumentRepository;

        public UploadAsyncTests()
        {
            _mockFileStorage = new Mock<IFileStorageService>();
            _mockDocumentRepository = new Mock<IDocumentRepository>();

            _mockDocumentRepository.Setup(x => x.AddDocumentAsync(It.IsAny<Document>(), It.IsAny<DocumentActivityLog>()))
                .ReturnsAsync((Document doc, DocumentActivityLog log) =>
                {
                    doc.DocumentId = 1;
                    return doc;
                });
        }

        private DocumentService CreateService() => new DocumentService(_mockDocumentRepository.Object, _mockFileStorage.Object);

        [Fact]
        public async Task UploadAsync_ThrowsIfExtensionNotAllowed()
        {
            var service = CreateService();
            var stream = new MemoryStream(new byte[10]);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UploadAsync(stream, "file.exe", "title", "cat", 1));

            Assert.Contains("extension", ex.Message.ToLower());
            _mockDocumentRepository.Verify(x => x.AddDocumentAsync(It.IsAny<Document>(), It.IsAny<DocumentActivityLog>()), Times.Never);
        }

        [Theory]
        [InlineData("document.pdf")]
        [InlineData("spreadsheet.xlsx")]
        [InlineData("presentation.pptx")]
        [InlineData("notes.txt")]
        [InlineData("image.png")]
        [InlineData("photo.jpg")]
        [InlineData("photo.jpeg")]
        [InlineData("graphic.gif")]
        [InlineData("doc.docx")]
        public async Task UploadAsync_AllowsValidExtensions(string fileName)
        {
            _mockFileStorage.Setup(x => x.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>()))
                .ReturnsAsync("user/personal/file.ext");

            var service = CreateService();
            var stream = new MemoryStream(new byte[1000]);

            var result = await service.UploadAsync(stream, fileName, "title", "cat", 1);

            Assert.NotNull(result);
            Assert.Equal("title", result.Title);
            _mockDocumentRepository.Verify(x => x.AddDocumentAsync(It.IsAny<Document>(), It.IsAny<DocumentActivityLog>()), Times.Once);
        }

        [Fact]
        public async Task UploadAsync_ThrowsIfFileTooLarge()
        {
            var service = CreateService();
            var stream = new MemoryStream(new byte[30 * 1024 * 1024]);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UploadAsync(stream, "file.pdf", "title", "cat", 1));

            Assert.Contains("size", ex.Message.ToLower());
            _mockDocumentRepository.Verify(x => x.AddDocumentAsync(It.IsAny<Document>(), It.IsAny<DocumentActivityLog>()), Times.Never);
        }

        [Fact]
        public async Task UploadAsync_ThrowsIfFileEmpty()
        {
            var service = CreateService();
            var stream = new MemoryStream(new byte[0]);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UploadAsync(stream, "file.pdf", "title", "cat", 1));

            Assert.Contains("size", ex.Message.ToLower());
            _mockDocumentRepository.Verify(x => x.AddDocumentAsync(It.IsAny<Document>(), It.IsAny<DocumentActivityLog>()), Times.Never);
        }

        [Fact]
        public async Task UploadAsync_AllowsMaxSizeFile()
        {
            _mockFileStorage.Setup(x => x.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>()))
                .ReturnsAsync("user/personal/file.pdf");

            var service = CreateService();
            var stream = new MemoryStream(new byte[25 * 1024 * 1024]);

            var result = await service.UploadAsync(stream, "document.pdf", "title", "cat", 1);

            Assert.NotNull(result);
            Assert.Equal(25 * 1024 * 1024, result.FileSize);
            Assert.Equal("title", result.Title);
        }

        [Fact]
        public async Task UploadAsync_PersistsCorrectMetadata()
        {
            _mockFileStorage.Setup(x => x.SaveFileAsync(It.IsAny<Stream>(), "test.pdf", 42, 99))
                .ReturnsAsync("42/99/guid.pdf");

            Document? persistedDocument = null;
            DocumentActivityLog? persistedLog = null;

            _mockDocumentRepository.Setup(x => x.AddDocumentAsync(It.IsAny<Document>(), It.IsAny<DocumentActivityLog>()))
                .Callback<Document, DocumentActivityLog>((doc, log) =>
                {
                    persistedDocument = doc;
                    persistedLog = log;
                    doc.DocumentId = 7;
                })
                .ReturnsAsync((Document doc, DocumentActivityLog log) => doc);

            var service = CreateService();
            var stream = new MemoryStream(new byte[5000]);

            var result = await service.UploadAsync(stream, "test.pdf", "Test Document", "Testing", 42, 99, "Test description", "tag1,tag2");

            Assert.Equal("Test Document", result.Title);
            Assert.Equal("Testing", result.Category);
            Assert.Equal("Test description", result.Description);
            Assert.Equal("tag1,tag2", result.Tags);
            Assert.Equal(42, result.UploaderId);
            Assert.Equal(99, result.AssociatedProjectId);
            Assert.Equal("42/99/guid.pdf", result.FilePath);
            Assert.Equal(5000, result.FileSize);
            Assert.Equal(7, result.DocumentId);

            Assert.NotNull(persistedDocument);
            Assert.NotNull(persistedLog);
            Assert.Equal("Test Document", persistedDocument!.Title);
            Assert.Equal(42, persistedLog!.PerformedByUserId);
            Assert.Equal("upload", persistedLog.ActionType);
        }

        [Fact]
        public async Task UploadAsync_LogsActivityRecord()
        {
            _mockFileStorage.Setup(x => x.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>()))
                .ReturnsAsync("path/to/file.pdf");

            var service = CreateService();
            var stream = new MemoryStream(new byte[1000]);

            await service.UploadAsync(stream, "test.pdf", "title", "cat", 1);

            _mockDocumentRepository.Verify(
                x => x.AddDocumentAsync(It.IsAny<Document>(), It.Is<DocumentActivityLog>(log =>
                    log.ActionType == "upload" && log.PerformedByUserId == 1 && log.Metadata!.Contains("simulated"))),
                Times.Once);
        }

        [Fact]
        public async Task UploadAsync_CommitsOnSuccess()
        {
            _mockFileStorage.Setup(x => x.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>()))
                .ReturnsAsync("path/to/file.pdf");

            var service = CreateService();
            var stream = new MemoryStream(new byte[1000]);

            await service.UploadAsync(stream, "test.pdf", "title", "cat", 1);

            _mockDocumentRepository.Verify(x => x.AddDocumentAsync(It.IsAny<Document>(), It.IsAny<DocumentActivityLog>()), Times.Once);
            _mockFileStorage.Verify(x => x.DeleteFileAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task UploadAsync_RollsBackAndCleanupOnDatabaseFailure()
        {
            _mockFileStorage.Setup(x => x.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>()))
                .ReturnsAsync("path/to/file.pdf");
            _mockFileStorage.Setup(x => x.DeleteFileAsync("path/to/file.pdf")).Returns(Task.CompletedTask);
            _mockDocumentRepository.Setup(x => x.AddDocumentAsync(It.IsAny<Document>(), It.IsAny<DocumentActivityLog>()))
                .ThrowsAsync(new Exception("DB Error"));

            var service = CreateService();
            var stream = new MemoryStream(new byte[1000]);

            var ex = await Assert.ThrowsAsync<Exception>(() =>
                service.UploadAsync(stream, "test.pdf", "title", "cat", 1));

            Assert.Contains("DB Error", ex.Message);
            _mockFileStorage.Verify(x => x.DeleteFileAsync("path/to/file.pdf"), Times.Once);
        }

        [Theory]
        [InlineData("file.pdf", "application/pdf")]
        [InlineData("file.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
        [InlineData("file.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
        [InlineData("file.pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation")]
        [InlineData("file.png", "image/png")]
        [InlineData("file.jpg", "image/jpeg")]
        [InlineData("file.jpeg", "image/jpeg")]
        [InlineData("file.gif", "image/gif")]
        public async Task UploadAsync_SetsCorrectContentType(string fileName, string expectedContentType)
        {
            _mockFileStorage.Setup(x => x.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>()))
                .ReturnsAsync("path/to/file");

            var service = CreateService();
            var stream = new MemoryStream(new byte[1000]);

            var result = await service.UploadAsync(stream, fileName, "title", "cat", 1);

            Assert.Equal(expectedContentType, result.ContentType);
        }

        public void Dispose()
        {
            // Nothing to dispose.
        }
    }
}

using System;
using System.Collections.Generic;

namespace ContosoDashboard.Models
{
    public class Document
    {
        public int DocumentId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Category { get; set; } = string.Empty;
        public string? Tags { get; set; }
        public int UploaderId { get; set; }
        public DateTime UploadDateTime { get; set; }
        public long FileSize { get; set; }
        public string ContentType { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public int? AssociatedProjectId { get; set; }

        public User? Uploader { get; set; }
        public Project? AssociatedProject { get; set; }
        public ICollection<DocumentShare>? Shares { get; set; }
        public ICollection<DocumentActivityLog>? ActivityLogs { get; set; }
    }
}

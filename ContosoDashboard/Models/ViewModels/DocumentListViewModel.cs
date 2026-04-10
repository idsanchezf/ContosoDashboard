using System.Collections.Generic;
using ContosoDashboard.Models;

namespace ContosoDashboard.Models.ViewModels
{
    public class DocumentSearchRequest
    {
        public string? SearchText { get; set; }
        public string? Category { get; set; }
        public int? ProjectId { get; set; }
        public string SortBy { get; set; } = "UploadDateTime";
        public bool Ascending { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int? SharedWithUserId { get; set; } // NEW: filter for shared-with-me
    }

    public class DocumentSearchResult
    {
        public List<Document> Documents { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class DocumentListViewModel
    {
        public string SearchText { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int? ProjectId { get; set; }
        public string SortBy { get; set; } = "UploadDateTime";
        public bool Ascending { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalCount { get; set; }
        public List<Project> ProjectOptions { get; set; } = new();
        public List<Document> Documents { get; set; } = new();
        public List<string> Categories { get; set; } = new()
        {
            "Specification",
            "Design",
            "Implementation",
            "Testing",
            "Deployment",
            "Training",
            "Other"
        };
        public bool SharedWithMe { get; set; } = false; // NEW: for checkbox
    }
}

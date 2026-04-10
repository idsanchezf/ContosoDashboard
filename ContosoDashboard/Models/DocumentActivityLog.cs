using System;

namespace ContosoDashboard.Models
{
    public class DocumentActivityLog
    {
        public int ActivityId { get; set; }
        public int DocumentId { get; set; }
        public string ActionType { get; set; } = string.Empty;
        public int PerformedByUserId { get; set; }
        public DateTime PerformedAt { get; set; }
        public string? Metadata { get; set; }

        public Document? Document { get; set; }
        public User? PerformedByUser { get; set; }
    }
}

using System;

namespace ContosoDashboard.Models
{
    public class DocumentShare
    {
        public int DocumentShareId { get; set; }
        public int DocumentId { get; set; }
        public int? SharedWithUserId { get; set; }
        public int? SharedWithTeamId { get; set; }
        public int SharedByUserId { get; set; }
        public DateTime SharedDateTime { get; set; }

        public Document? Document { get; set; }
        public User? SharedByUser { get; set; }
    }
}

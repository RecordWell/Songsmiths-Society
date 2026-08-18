using SS_Website.Areas.Identity.Data;

namespace SS_Website.Models
{
    public class ReportModel
    {
        public class Report
        {
            public int Id { get; set; }

            public required string ReporterId { get; set; }
            public SS_WebsiteUser? Reporter { get; set; } // Nav property

            public int? TopicId { get; set; }
            public TopicModel? Topic { get; set; } // Nav property

            public int? ReplyId { get; set; }
            public ReplyModel? Reply { get; set; } // Nav property
            public required string Reason { get; set; } 
            public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

            public bool IsReviewed { get; set; } = false;
            public string? ReviewedById { get; set; }
            public SS_WebsiteUser? ReviewedBy { get; set; } // Nav property
        }

    }
}

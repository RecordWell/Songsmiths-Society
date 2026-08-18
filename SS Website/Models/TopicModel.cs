using SS_Website.Areas.Identity.Data;
using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using static SS_Website.Models.ReportModel;

namespace SS_Website.Models
{
    public class TopicModel
    {
        public int Id { get; set; }
        public int TagId { get; set; }
        public virtual TagModel Tag { get; set; } = null!;
        public string UserId { get; set; } = null!;
        public virtual SS_WebsiteUser? User { get; set; } = null!;
        public string Title { get; set; } = string.Empty;
        [Required (ErrorMessage = "Content is required")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? EditedOn { get; set; }
        [Required(ErrorMessage = "Please provide a reason")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? EditReason { get; set; } = string.Empty;
        public string? EditedByUserId { get; set; } = string.Empty;
        public int ViewCount { get; set; }
        public bool IsLocked { get; set; }
        public bool IsPinned { get; set; }
        public DateTime LastActivityAt { get; set; }
        public string Slug { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
        public DateTime? DeletedOn { get; set; }
        public string? DeletedByUserId { get; set; }
        public ICollection<TopicVoteModel> TopicVotes { get; set; } = new List<TopicVoteModel>();
        public ICollection<TopicAttachmentModel> TopicAttachments { get; set; } = new List<TopicAttachmentModel>();
        public ICollection<ReplyModel> Replies { get; set; } = new List<ReplyModel>();
        public int Score => TopicVotes.Sum(v => v.Value);

        public int GetUserVote(string userId)
        {
            return TopicVotes.FirstOrDefault(v => v.UserId == userId)?.Value ?? 0;
        }
        public ICollection<Report> Reports { get; set; } = new List<Report>();

    }

}

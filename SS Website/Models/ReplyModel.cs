using Microsoft.Extensions.Hosting;
using SS_Website.Areas.Identity.Data;
using System.ComponentModel.DataAnnotations;
using static SS_Website.Models.ReportModel;

namespace SS_Website.Models
{
    public class ReplyModel
    {
        public int Id { get; set; }
        public int TopicId { get; set; }
        public virtual TopicModel? Topic { get; set; } = null!;
        public string UserId { get; set; } = null!;
        public virtual SS_WebsiteUser? User { get; set; } = null!;
        [Required(ErrorMessage = "Content is required")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedOn { get; set; }
        public int? ParentReplyId { get; set; }
        public virtual ReplyModel? ParentReply { get; set; }
        public ICollection<ReplyAttachmentModel> Attachments { get; set; } = new List<ReplyAttachmentModel>();        
        public virtual ICollection<ReplyModel> Children { get; set; } = new List<ReplyModel>();
        public ICollection<ReplyVoteModel> ReplyVotes { get; set; } = new List<ReplyVoteModel>();
        public string? EditedByUserId { get; set; }
        //[Required(ErrorMessage = "Please provide a reason")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? EditReason { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedOn { get; set; }
        public string? DeletedByUserId { get; set; }
        public int Score => ReplyVotes?.Sum(v => v.Value) ?? 0;
        public int GetUserVote(string userId)
        {
            return ReplyVotes?.FirstOrDefault(v => v.UserId == userId)?.Value ?? 0;
        }
        public ICollection<Report> Reports { get; set; } = new List<Report>();

    }

}

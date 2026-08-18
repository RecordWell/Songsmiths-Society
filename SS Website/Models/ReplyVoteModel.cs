using SS_Website.Areas.Identity.Data;

namespace SS_Website.Models
{
    public class ReplyVoteModel
    {
        public int Id { get; set; }
        public int ReplyId { get; set; }
        public virtual ReplyModel Reply { get; set; } = null!; // Nav property
        public string UserId { get; set; } = null!; // The one that votes
        public virtual SS_WebsiteUser User { get; set; } = null!; // Nav property
        public int Value { get; set; } // +1 for upvote, -1 for downvote, 0 for no vote.
    }

}

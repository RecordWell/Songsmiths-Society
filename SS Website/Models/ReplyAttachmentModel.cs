namespace SS_Website.Models
{
    public class ReplyAttachmentModel
    {
        public int Id { get; set; }

        public int ReplyId { get; set; }
        public ReplyModel Reply { get; set; } = null!; // Nav property

        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
    }

}

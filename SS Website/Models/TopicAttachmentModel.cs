namespace SS_Website.Models
{
    public class TopicAttachmentModel
    {
        public int Id { get; set; }

        public int TopicId { get; set; }
        public TopicModel Topic { get; set; } = null!; // Nav property

        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
    }

}

namespace SS_Website.Models.ViewModels
{
    public class ReportViewModel
    {
        public int TopicId { get; set; }
        public int? ReplyId { get; set; }
    }

}

// View model for _ReportModal.cshtml to pass the topic and reply id.
namespace SS_Website.Models.ViewModels
{
    public class CreateTopicViewModel
    {
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public int TagId { get; set; }
        public IFormFileCollection? Attachments { get; set; }
    }
}

// This view model is used for the Input fields in the CreateTopic.cshtml page.
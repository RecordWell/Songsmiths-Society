using SS_Website.Areas.Identity.Data;

namespace SS_Website.Models
{
    public class Notification
    {
        public int Id { get; set; }

        public string UserId { get; set; } = default!;   // receiver
        public SS_WebsiteUser User { get; set; } = default!; // Nav property, see Migrations

        public string Message { get; set; } = default!;
        public string? Link { get; set; }                // where clicking takes them

        public bool IsRead { get; set; } = false; // sets to true in Notifications.cshtml.cs
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public NotificationType Type { get; set; }
    }

    public enum NotificationType 
    {
        Reply,
        Mention,
        ReportUpdate,
        Vote,
        System
    } // This enum is used to categorize different types of notifications, see NotificationService.cs
}

using SS_Website.Models;

namespace SS_Website.Services
{
    public class NotificationService
    {
        private readonly ApplicationDbContext _context;

        public NotificationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task NotifyAsync(string userId, string message, string? link, NotificationType type)
        {
            var notif = new Notification
            {
                UserId = userId, // This userId correspond to the user you want to notify
                Message = message, 
                Link = link, // Set the link associated with the notification, if any
                Type = type 
            };

            _context.Notifications.Add(notif);
            await _context.SaveChangesAsync();
        }
    }

}

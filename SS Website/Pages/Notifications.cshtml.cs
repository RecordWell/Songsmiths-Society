using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS_Website.Areas.Identity.Data;
using SS_Website.Models;
using SS_Website.Services;

namespace SS_Website.Pages
{
    public class NotificationsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<SS_WebsiteUser> _userManager;

        public List<Notification> Notifications { get; set; } = new();

        public NotificationsModel(ApplicationDbContext context, UserManager<SS_WebsiteUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return;

            var cutoff = DateTime.UtcNow.AddDays(-30);

            // Clean up old notifications
            var oldNotifs = _context.Notifications.Where(n => n.CreatedAt < cutoff);
            _context.Notifications.RemoveRange(oldNotifs);
            await _context.SaveChangesAsync();

            // 1. Load notifications into memory as they currently are in the DB
            Notifications = await _context.Notifications
                .Where(n => n.UserId == user.Id)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }
        public async Task<IActionResult> OnPostMarkAllReadAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var unread = await _context.Notifications
                .Where(n => n.UserId == user.Id && !n.IsRead)
                .ToListAsync();

            foreach (var n in unread)
            {
                n.IsRead = true;
            } // Read all unread notifications in memory, then save changes in one batch to the DB

            await _context.SaveChangesAsync();
            return RedirectToPage();
        }
        public async Task<IActionResult> OnPostLinkClickAsync(int id)
        {
            // Find the specific notification that was clicked
            var notification = await _context.Notifications.FindAsync(id);

            if (notification != null)
            {
                // Mark it read right here on the server
                notification.IsRead = true;
                await _context.SaveChangesAsync();

                // Safely redirect the browser to the destination link
                if (!string.IsNullOrEmpty(notification.Link))
                {
                    return Redirect(notification.Link);
                }
            }

            // Fallback if the notification or link was missing
            return RedirectToPage();
        }
    }
}

/*
    Notification List

   - Post.cshtml.cs: create notification on reply creation
   - Post.cshtml.cs: create notification on mention in post or reply
   - Post.cshtml.cs: create notification for moderator when post is reported
   - ReportList.cshtml.cs: create notifications when report is reviewed
*/
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS_Website.Models;
using SS_Website.Services;
using System.Security.Claims;
using static SS_Website.Models.ReportModel;

namespace SS_Website.Pages.Moderator
{
    [Authorize(Roles = "Moderator, Admin")]
    public class ReportListModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationService _notifs;

        public ReportListModel(ApplicationDbContext context, NotificationService notifs)
        {
            _context = context;
            _notifs = notifs;
        }

        public List<Report> Reports { get; set; } = new();

        public async Task OnGetAsync(string? filter)
        {
            var query = _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.Topic)
                .Include(r => r.Reply)
                .AsQueryable(); // Start with the base query that includes all reports and their related data

            if (filter == "pending")
                query = query.Where(r => !r.IsReviewed); // shows only unresolved reports

            if (filter == "resolved")
                query = query.Where(r => r.IsReviewed); // shows only resolved reports

            Reports = await query
                .Include(r => r.Topic)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(); // Execute the query and get the list of reports, ordered by creation date (newest first)
        }
        public int GetReplyIndexInTopic(int? replyId, int? topicId)
        {
            if (replyId == null || topicId == null)
                return 0; // Return 0 or some default value if either is null

            var replies = _context.Reply
                .Where(r => r.TopicId == topicId)
                .OrderBy(r => r.CreatedAt)
                .Select(r => r.Id)
                .ToList(); // Get the list of reply IDs for the topic, ordered by creation date

            return replies.IndexOf(replyId.Value) + 1;
        } // This method calculates the index of a reply within its topic.

        public async Task<IActionResult> OnPostReviewedAsync(int id)
        {
            var report = await _context.Reports.FindAsync(id);
            if (report == null)
                return NotFound();

            var reviewerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            report.IsReviewed = true;
            report.ReviewedById = reviewerId;

            await _context.SaveChangesAsync();

            var reviewerName = await _context.Users.FindAsync(reviewerId);
            string reviewerDisplayName = reviewerName?.DisplayName ?? "a staff member";

            string notificationUrl = "/";
            if (report.TopicId != null)
            {
                notificationUrl = $"/Post/{report.TopicId}/{report.Topic?.Slug}";

                // If it's a reply report, append the reply query parameter!
                if (report.ReplyId != null)
                {
                    notificationUrl += $"?reply={report.ReplyId}";
                }
            }

            await _notifs.NotifyAsync(report.ReporterId,
                $"Your report has been reviewed by {reviewerDisplayName}.",
                notificationUrl,
                NotificationType.ReportUpdate);

            return RedirectToPage("ReportList");
        } // This method handles the POST request to mark a report as reviewed. It updates the report's status, saves the changes, and sends a notification to the reporter about the review outcome.

    }
}

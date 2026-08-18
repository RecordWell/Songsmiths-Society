using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS_Website.Areas.Identity.Data;
using SS_Website.Models;
using SS_Website.Services;
using System.Text.RegularExpressions;

namespace SS_Website.Pages
{
    public class SearchModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<SS_WebsiteUser> _userManager;

        public SearchModel(ApplicationDbContext context, UserManager<SS_WebsiteUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public string Query { get; set; } = "";
        public string Mode { get; set; } = "topic";

        public List<TopicModel> TopicResults { get; set; } = new();
        public List<SS_WebsiteUser> UserResults { get; set; } = new();
        public SS_WebsiteUser? CurrentUser { get; set; }
        public async Task OnGetAsync(string q, string mode = "topic")
        {
            CurrentUser = await _userManager.GetUserAsync(User);
            Query = q ?? "";
            Mode = mode;

            if (string.IsNullOrWhiteSpace(Query))
                return;

            switch (mode)
            {
                case "topic":
                    IQueryable<TopicModel> topicQuery = _context.Topics
                        .Include(t => t.User)
                        .Include(t => t.Tag)
                        .Where(t => t.Title.Contains(Query)); // Query only topic titles for "topic" mode

                    if (!User.IsInRole("Admin") && !User.IsInRole("Moderator"))
                    {
                        topicQuery = topicQuery.Where(t => !t.IsDeleted);
                    } // Regular users should not see deleted topics, while Admins and Moderators can see them for moderation purposes.

                    TopicResults = await topicQuery
                        .OrderByDescending(t => t.CreatedAt)
                        .ToListAsync(); // List of topics matching the search query, ordered by creation date (newest first)
                    break;

                case "content":
                    IQueryable<TopicModel> contentQuery = _context.Topics
                        .Include(t => t.User)
                        .Include(t => t.Tag)
                        .Where(t => t.Content.Contains(Query));

                    if (!User.IsInRole("Admin") && !User.IsInRole("Moderator"))
                    {
                        contentQuery = contentQuery.Where(t => !t.IsDeleted);
                    }

                    TopicResults = await contentQuery
                        .OrderByDescending(t => t.CreatedAt)
                        .ToListAsync(); // Same as above, but searching within the content of the topics instead of the title.
                    break;

                case "users":
                    UserResults = await _context.Users
                        .Where(u => (u.DisplayName ?? "").Contains(Query) || (u.UserName ?? "").Contains(Query))
                        .ToListAsync(); // List of users whose DisplayName or UserName are matching the search query
                    break;
            }
        }
        public string Highlight(string text, string query)
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(query))
                return text;

            var escapedQuery = Regex.Escape(query);
            return Regex.Replace(
                text,
                escapedQuery,
                match => $"<span class=\"search-highlight\">{match.Value}</span>",
                RegexOptions.IgnoreCase
            ); // This method takes a text and a search query, and wraps all occurrences of the query in the text with a <span> that has a CSS class for highlighting. It uses regular expressions to find matches, ignoring case sensitivity.
        }

    }
}
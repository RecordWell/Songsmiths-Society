using Azure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS_Website.Areas.Identity.Data;
using SS_Website.Models;
using SS_Website.Services;
using System.Security.Claims;
using static SS_Website.Models.ReportModel;

namespace SS_Website.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<SS_WebsiteUser> _userManager;

        public IndexModel(ApplicationDbContext context, UserManager<SS_WebsiteUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public List<TopicModel> Topics { get; set; } = new(); 
        public int UnreadCount { get; set; }
        public string? SelectedTag { get; set; }

        public async Task OnGetAsync(string? tag)
        {
            var query = _context.Topics 
                .Include(t => t.User)
                .Include(t => t.Tag)
                .Include(t => t.Replies)
                .OrderByDescending(t => t.IsPinned) 
                .ThenByDescending(t => t.LastActivityAt) 
                .AsQueryable(); // Start with base query including necessary relationships

            if (!string.IsNullOrEmpty(tag))
            {
                query = query.Where(t => t.Tag.Name == tag);
            } // Apply tag filter if provided

            Topics = await query.Where(t => !t.IsDeleted).ToListAsync(); // Execute the query and get the list of topics
            SelectedTag = tag; // Store the selected tag for use in the view

            if (User.Identity?.IsAuthenticated == true) 
            { 
                var user = await _userManager.GetUserAsync(User); 
                if (user != null)
                    UnreadCount = await _context.Notifications.Where(n => n.UserId == user.Id && !n.IsRead).CountAsync(); 
            } // Check if the user is authenticated and get the unread notification count   
        }
    }
}

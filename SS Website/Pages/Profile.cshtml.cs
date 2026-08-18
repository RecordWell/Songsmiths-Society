using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SS_Website.Areas.Identity.Data;
using SS_Website.Models;
using SS_Website.Services;
using System.ComponentModel.DataAnnotations;

namespace SS_Website.Pages
{
    [Authorize] // From ALlowAnonymous to Authorize
    public class ProfileModel : PageModel
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;
        private readonly ApplicationDbContext _applicationDbContext;
        public ProfileModel(UserManager<SS_WebsiteUser> userManager, ApplicationDbContext applicationDbContext)
        {
            _userManager = userManager;
            _applicationDbContext = applicationDbContext;
        }

        public SS_WebsiteUser? CurrentUser { get; set; } = null!; // this is the user whose profile we are viewing, not necessarily the logged in user
        public class UserActivity
        {
            public DateTime CreatedAt { get; set; }
            public string Type { get; set; } = ""; // this is either topic or reply
            public TopicModel? Topic { get; set; } // Nav property 
            public ReplyModel? Reply { get; set; } // Nav property
        }

        public List<UserActivity> Activities { get; set; } = new(); // this is a combined list of the user's topics and replies, sorted by CreatedAt

        public async Task<IActionResult> OnGetAsync(string userName)
        {
            if (string.IsNullOrEmpty(userName))
                return RedirectToPage("/Views/UserNotFound"); // if no username is provided, redirect to the UserNotFound page

            CurrentUser = await _userManager.FindByNameAsync(userName); // find the user by their username, if they don't exist, redirect to the UserNotFound page.

            if (CurrentUser == null)
                return RedirectToPage("/Views/UserNotFound"); 

            if (!User.IsInRole("Admin") && !User.IsInRole("Moderator") && !User.IsInRole("User"))
                return RedirectToPage("/Views/LoginRequired"); // if the user is not logged in, redirect to the LoginRequired page

            var topics = await _applicationDbContext.Topics.Include(t => t.Tag).Where(t => t.UserId == CurrentUser.Id).ToListAsync();
            var replies = await _applicationDbContext.Reply.Include(r => r.Topic).Where(r => r.UserId == CurrentUser.Id).ToListAsync(); 

            Activities = topics.Select(t => new UserActivity 
            { 
                CreatedAt = t.CreatedAt, 
                Type = "Topic", Topic = t 
            })
            .Concat(replies.Select(r => new UserActivity 
            { 
                CreatedAt = r.CreatedAt, 
                Type = "Reply", Reply = r,
                Topic = r.Topic
            })).OrderByDescending(a => a.CreatedAt).ToList(); // combine the topics and replies into a single list of activities, sorted by CreatedAt

            return Page();
        }
        public string RemoveQuotedLines(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return string.Empty;

            var lines = content
                .Split('\n')
                .Where(line => !line.TrimStart().StartsWith(">"))
                .ToList();

            return string.Join("\n", lines).Trim();
        } // Removes lines that start with ">" from the content, which are typically used for quoting in forums. This is used to display a cleaner preview of the user's replies on their profile page.

    }
}

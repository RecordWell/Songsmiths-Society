using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.IdentityModel.Tokens;
using SS_Website.Areas.Identity.Data;

namespace SS_Website.Pages.Moderator
{
    [Authorize(Roles = "Admin,Moderator")]
    public class BannedUsersListModel : PageModel
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;
        public BannedUsersListModel(UserManager<SS_WebsiteUser> userManager)
        {
            _userManager = userManager;
        }
        public List<SS_WebsiteUser> BannedUsers { get; set; } = new();

        public async Task<IActionResult> OnGet(string? filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || !(await _userManager.IsInRoleAsync(user, "Moderator") || await _userManager.IsInRoleAsync(user, "Admin")))
            {
                return RedirectToPage("/AccessDenied"); // Redirect to an access denied page if the user is not a moderator or admin
            }

            var bannedUser = _userManager.Users
                .Where
                (u => (u.IsBanned && u.BanUntil == null) ||
                (u.BanUntil.HasValue && u.BanUntil > DateTime.Now)); // Get all banned users (both temporary and permanent)


            if (filter == "temporary") 
                bannedUser = bannedUser.Where(u => u.BanUntil.HasValue && u.BanUntil > DateTime.Now); // Filter temporary bans
            if (filter == "permanent") 
                bannedUser = bannedUser.Where(u => u.IsBanned && u.BanUntil == null); // Filter permanent bans

            BannedUsers = bannedUser
                .OrderBy(u => u.BanUntil)
                .ThenBy(u => u.BanUntil == null)
                .ToList(); // Order by BanUntil (soonest first), then put permanent bans at the end

            return Page();
        }
    }
}

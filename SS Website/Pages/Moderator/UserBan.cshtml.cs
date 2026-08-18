using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SS_Website.Areas.Identity.Data;
using System.Security.Claims;

namespace SS_Website.Pages.Moderator
{
    [Authorize(Roles = "Admin,Moderator")]
    public class UserBanModel : PageModel
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;
        public UserBanModel(UserManager<SS_WebsiteUser> userManager)
        {
            _userManager = userManager;
        }

        public SS_WebsiteUser TargetUser { get; set; } = default!;

        public async Task<IActionResult> OnGetAsync(string username)
        {
            var user = await _userManager.FindByNameAsync(username);

            if (user == null) 
                return NotFound();

            TargetUser = user;

            return Page();
        }

        public async Task<IActionResult> OnPostBanAsync(string username, string reason, DateTime? banUntil)
        {
            var user = await _userManager.FindByNameAsync(username); // target user to be banned
            if (user == null) return NotFound();

            var moderator = await _userManager.GetUserAsync(User); // moderator performing the ban

            if (moderator == null)
            {
                return NotFound();
            }

            // get roles of both moderator and target user to enforce role-based restrictions
            var moderatorRoles = await _userManager.GetRolesAsync(moderator); 
            var targetRoles = await _userManager.GetRolesAsync(user);

            // prevent banning Admins
            if (targetRoles.Contains("Admin")) 
            { 
                ModelState.AddModelError("", "You cannot ban an administrator.");
                TargetUser = user;
                return Page(); 
            } 
            
            // prevent Moderators from banning other Moderators
            if (targetRoles.Contains("Moderator") && moderatorRoles.Contains("Moderator")) 
            { 
                ModelState.AddModelError("", "Moderators cannot ban other moderators.");
                TargetUser = user;
                return Page(); 
            }

            // At this point: 
            // Admin banning Moderator is allowed 
            // Admin banning User is allowed 
            // Moderator banning User is allowed
            
            user.BanReason = reason; 
            user.IsBannedBy = moderator.DisplayName;

            if (banUntil.HasValue)
            { 
                user.IsBanned = false; 
                user.BanUntil = banUntil; 
            } 
            else 
            { 
                user.IsBanned = true; 
                user.BanUntil = null; 
            }

            await _userManager.UpdateAsync(user);

            return RedirectToPage($"/Profile", new { username = user.UserName });
        }

        public async Task<IActionResult> OnPostUnbanAsync(string username)
        {
            var user = await _userManager.FindByNameAsync(username);
            if (user == null) return NotFound();

            var moderator = await _userManager.GetUserAsync(User);
            if (moderator == null) return NotFound();

            var moderatorRoles = await _userManager.GetRolesAsync(moderator);
            var targetRoles = await _userManager.GetRolesAsync(user);

            // Prevent unbanning Admins (nobody should unban admins)
            if (targetRoles.Contains("Admin"))
            {
                ModelState.AddModelError("", "You cannot unban an administrator.");
                TargetUser = user;
                return Page();
            }

            // Prevent Moderators from unbanning other Moderators
            if (targetRoles.Contains("Moderator") && moderatorRoles.Contains("Moderator"))
            {
                ModelState.AddModelError("", "Moderators cannot unban other moderators.");
                TargetUser = user;
                return Page();
            }

            // Allowed:
            // Admin unbanning Moderator
            // Admin unbanning User
            // Moderator unbanning User

            user.IsBanned = false;
            user.BanReason = null;
            user.BanUntil = null;
            user.IsBannedBy = null;

            await _userManager.UpdateAsync(user);

            return RedirectToPage($"/Profile", new { username = user.UserName });
        }

    }
}

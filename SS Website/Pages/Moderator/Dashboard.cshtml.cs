using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SS_Website.Areas.Identity.Data;
using SS_Website.Services;

namespace SS_Website.Pages.Moderator
{
    [Authorize(Roles = "Admin,Moderator")]
    public class DashboardModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<SS_WebsiteUser> _userManager;

        public DashboardModel(ApplicationDbContext context, UserManager<SS_WebsiteUser> userManager)
        {
            _userManager = userManager;
            _context = context;
        }
        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || !(await _userManager.IsInRoleAsync(user, "Moderator") || await _userManager.IsInRoleAsync(user, "Admin")))
            {
                return RedirectToPage("/AccessDenied"); // Redirect to an access denied page if the user is not a moderator or admin
            }
            return Page();
        }
    }
}

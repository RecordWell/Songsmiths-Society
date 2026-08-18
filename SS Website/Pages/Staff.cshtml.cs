using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SS_Website.Areas.Identity.Data;
using System.Threading.Tasks;

namespace SS_Website.Pages
{
    public class StaffModel : PageModel
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;
        public StaffModel(UserManager<SS_WebsiteUser> userManager)
        {
            _userManager = userManager;
        }
        public List<SS_WebsiteUser> Admins { get; set; } = new();
        public List<SS_WebsiteUser> Moderators { get; set; } = new();
        public async Task OnGet()
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            Admins = admins.OrderBy(u => u.UserName).ToList();

            var moderators = await _userManager.GetUsersInRoleAsync("Moderator");
            Moderators = moderators.OrderBy(u => u.UserName).ToList();

        }
    }
}

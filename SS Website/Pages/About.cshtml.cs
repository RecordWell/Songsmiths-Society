using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SS_Website.Areas.Identity.Data;
using System.Threading.Tasks;

namespace SS_Website.Pages
{
    public class AboutModel : PageModel
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;
        public AboutModel(UserManager<SS_WebsiteUser> userManager)
        {
            _userManager = userManager;
        }

        public SS_WebsiteUser? CurrentUser { get; set; } = new();

        public async Task OnGet()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                CurrentUser = await _userManager.GetUserAsync(User);
            }
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SS_Website.Areas.Identity.Data;

namespace SS_Website.Pages
{
    [AllowAnonymous]
    public class AccessDeniedModel : PageModel
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;
        public AccessDeniedModel(UserManager<SS_WebsiteUser> userManager)
        {
            _userManager = userManager;
        }
        public void OnGet()
        {
            var user = _userManager.GetUserAsync(User);
        }
    }
}

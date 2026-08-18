using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SS_Website.Areas.Identity.Data;

namespace SS_Website.ViewComponents
{
    public class UserNavViewComponent : ViewComponent
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;

        public UserNavViewComponent(UserManager<SS_WebsiteUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (User.Identity!.IsAuthenticated)
            {
                var user = await _userManager.GetUserAsync((System.Security.Claims.ClaimsPrincipal)User);
                return View("Default", user);
            }
            else
            {
                return View("LoggedOut");
            }
        }
    }
}

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SS_Website.Areas.Identity.Data;

namespace SS_Website.Services
{
    public class BanCheckFilter : IAsyncAuthorizationFilter
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;

        public BanCheckFilter(UserManager<SS_WebsiteUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var path = context.HttpContext.Request.Path.Value; // Get the current request path

            if (path != null && path.Contains("AccessDenied", StringComparison.OrdinalIgnoreCase)) // If the user is already on the AccessDenied page, do not perform the ban check to avoid an infinite redirect loop
                return;

            var httpUser = context.HttpContext.User; // Get the current HttpContext user

            if (httpUser?.Identity?.IsAuthenticated != true)
                return;

            var user = await _userManager.GetUserAsync(httpUser); // Get the current user
            if (user == null)
                return;
            
            if (user.IsCurrentlyBanned) 
            { 
                context.Result = new RedirectToPageResult("/AccessDenied"); // Redirect banned users to the AccessDenied page
            }
        } // This method checks if the user is authenticated and if they are currently banned. If they are banned, it redirects them to the AccessDenied page. See Program.cs for where this filter is applied globally to all controllers and Razor Pages.
    }

}

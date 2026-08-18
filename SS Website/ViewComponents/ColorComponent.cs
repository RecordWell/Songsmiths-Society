using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SS_Website.Areas.Identity.Data;

namespace SS_Website.ViewComponents
{
    public class ColorComponent
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;
        public ColorComponent(UserManager<SS_WebsiteUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<SS_WebsiteUser?> GetUserByIdAsync(string id)
        {
            return await _userManager.FindByIdAsync(id);
        } // this redundant atm but might be useful later
        public async Task<SS_WebsiteUser?> GetUserByNameAsync(string username)
        {
            return await _userManager.FindByNameAsync(username);
        }

        public async Task<string> GetNameColorClassAsync(SS_WebsiteUser? user)
        {
            if (user == null)
                return "role-user";

            var roles = await _userManager.GetRolesAsync(user);

            if (roles.Contains("Admin"))
                return "role-admin";
            else if (roles.Contains("Moderator"))
                return "role-moderator";
            else
                return "role-user";
        }
        public async Task<string> GetColorClassFromUsernameAsync(string username)
        {
            var user = await GetUserByNameAsync(username);
            return await GetNameColorClassAsync(user);
        }
        public async Task<string> GetRoleNameAsync(SS_WebsiteUser? user)
        {
            if (user == null)
                return "User";

            var roles = await _userManager.GetRolesAsync(user);
            return roles.FirstOrDefault() ?? "User";
        }
        public string GetTagColorClass(string tagName)
        {
            return tagName.ToLower() switch
            { "general discussion" => "bg-success",
                "help and support" => "bg-danger",
                "announcement" => "bg-info",
                "suggestions" => "bg-warning",
                "others" => "bg-secondary",
                _ => "bg-secondary" 
            };
        } 
    }
}

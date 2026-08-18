using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS_Website.Areas.Identity.Data;

namespace SS_Website.Pages.Moderator.Admin
{
    public class ManageUserRolesModel : PageModel
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public ManageUserRolesModel(
            UserManager<SS_WebsiteUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        public List<SS_WebsiteUser> FoundUsers { get; set; } = new(); // populated on GET, used to display search results and their current roles
        public List<string>? AllRoles { get; set; } // populated on GET, used to populate the dropdown list of roles for each user

        [BindProperty]
        public Dictionary<string, string?> UserRoles { get; set; } = new(); // populated on GET, used to display each user's current role; updated on POST, used to update the user's role in the DB

        public async Task OnGetAsync()
        {
            AllRoles = await _roleManager.Roles
                .Select(r => r.Name!) 
                .ToListAsync(); /* Get the names of the roles */

            if (!string.IsNullOrWhiteSpace(Search)) /* If they wrote something in the search bar */
            {
                FoundUsers = await _userManager.Users
                    .Where(u => u.UserName!.Contains(Search) || u.DisplayName.Contains(Search))
                    .OrderBy(u => u.UserName)
                    .ToListAsync(); /* Get the users whose username or display name contains the search term value */

                foreach (var user in FoundUsers) /* For each user found, get their current role */
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    UserRoles[user.Id] = roles.FirstOrDefault(); // FirstOrDefault as users will always have 1 role only
                }
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            AllRoles = await _roleManager.Roles
                .Select(r => r.Name!)
                .ToListAsync(); /* Get the names of the roles */

            foreach (var key in Request.Form.Keys) // Request.Form contains all the form data submitted, including the dropdowns for role selection which are named like "SelectedRole_{UserId}"
            {
                if (key.StartsWith("SelectedRole_"))
                {
                    // Extract the User ID out of the HTML element name (e.g., "SelectedRole_123" -> "123")
                    var userId = key.Replace("SelectedRole_", "");
                    var selectedRole = Request.Form[key].ToString(); // Get the selected role for this user from the form data

                    if (string.IsNullOrWhiteSpace(selectedRole)) 
                        continue; // If no role was selected for this user, skip to the next one, this is always false

                    /*Fetch only this targeted user directly from the DB*/
                    var user = await _userManager.FindByIdAsync(userId);
                    if (user == null)
                        continue; // Always not null

                    var currentRoles = await _userManager.GetRolesAsync(user);

                    // Update the role only if it is different from their current one
                    if (!currentRoles.Contains(selectedRole))
                    {
                        await _userManager.RemoveFromRolesAsync(user, currentRoles);
                        await _userManager.AddToRoleAsync(user, selectedRole);
                    }
                }
            }
            return RedirectToPage(new { Search });
        }
    }
}
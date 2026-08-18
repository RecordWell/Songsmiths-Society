using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SS_Website.Areas.Identity.Data;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;

namespace SS_Website.Areas.Identity.Pages.Account
{
    [Authorize]
    public class SettingsModel : PageModel
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;

        public SettingsModel(UserManager<SS_WebsiteUser> userManager)
        {
            _userManager = userManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();
        public class InputModel
        {
            [Required, StringLength(50)]
            public string DisplayName { get; set; } = string.Empty;

            [StringLength(500)]
            public string? Description { get; set; }

            public string? MemberTitle { get; set; }

            [EmailAddress]
            public string Email { get; set; } = string.Empty;
            public string? ProfileUrl{ get; set; }
            public IFormFile? ProfilePhoto { get; set; }
            public bool RemovePhoto { get; set; }
        }
        public SS_WebsiteUser TargetUser { get; set; } = default!;
        public class UnicodeNameAttribute : ValidationAttribute
        {
            protected override ValidationResult? IsValid(object? value, ValidationContext context)
            {
                var input = value as string;

                if (string.IsNullOrWhiteSpace(input))
                    return ValidationResult.Success;

                foreach (var c in input)
                {
                    if (!(char.IsLetter(c) || char.IsDigit(c) || c == ' '))
                        return new ValidationResult(ErrorMessage);
                }

                return ValidationResult.Success;
            }
        }

        public static string NormalizeName(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            var normalized = input
                .Trim()
                .ToLowerInvariant()
                .Normalize(NormalizationForm.FormD);

            var sb = new StringBuilder();

            foreach (var c in normalized)
            {
                if (Char.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }

            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        public async Task<IActionResult> OnGetAsync(string? username)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return NotFound("User not found.");

            // If no username provided, user is editing their own settings
            if (string.IsNullOrEmpty(username))
                username = currentUser.UserName;

            // Ensure username is never null
            username = string.IsNullOrWhiteSpace(username)
                ? currentUser.UserName
                : username;

            // Load the target user into a nullable variable
            var foundUser = await _userManager.FindByNameAsync(username!); // Extra var to avoid nullable warning

            // Null check BEFORE assigning to TargetUser
            if (foundUser == null)
                return NotFound("User not found.");

            TargetUser = foundUser; // No warning

            if (TargetUser == null)
                return NotFound("User not found.");

            var currentRoles = await _userManager.GetRolesAsync(currentUser);
            var targetRoles = await _userManager.GetRolesAsync(TargetUser);

            bool isAdmin = currentRoles.Contains("Admin");
            bool isModerator = currentRoles.Contains("Moderator");

            // Users can only edit themselves
            if (!isAdmin && !isModerator && TargetUser.Id != currentUser.Id)
                return RedirectToPage("/AccessDenied");

            // Moderators cannot edit Admins
            if (isModerator && targetRoles.Contains("Admin"))
                return RedirectToPage("/AccessDenied");

            // Moderators cannot edit other Moderators (unless it's themselves)
            if (isModerator && targetRoles.Contains("Moderator") && TargetUser.Id != currentUser.Id)
                return RedirectToPage("/AccessDenied");

            // Load settings into Input
            Input.DisplayName = TargetUser.DisplayName ?? "";
            Input.Description = TargetUser.Description;
            Input.MemberTitle = TargetUser.MemberTitle;
            Input.Email = TargetUser.Email ?? "";
            Input.ProfileUrl = string.IsNullOrWhiteSpace(TargetUser.ProfileUrl)
                ? "/assets/images/avatars/Anonymous.png"
                : TargetUser.ProfileUrl;

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? username)
        {
            if (!ModelState.IsValid) return Page(); // Current logged-in user
            var currentUser = await _userManager.GetUserAsync(User); 
            
            if (currentUser == null) 
                return NotFound("User not found.");

            // Determine which user is being edited
            if (string.IsNullOrEmpty(username)) 
                username = currentUser.UserName;

            // Ensure username is never null
            username = string.IsNullOrWhiteSpace(username)
                ? currentUser.UserName
                : username;

            // Load the target user into a nullable variable
            var foundUser = await _userManager.FindByNameAsync(username!); // extra variable to avoid nullable warning

            // Null check BEFORE assigning to TargetUser
            if (foundUser == null)
                return NotFound("User not found.");

            TargetUser = foundUser; // No warning

            if (TargetUser == null)
                return NotFound("User not found.");

            // Role checks
            var currentRoles = await _userManager.GetRolesAsync(currentUser); 
            var targetRoles = await _userManager.GetRolesAsync(TargetUser); 
            bool isAdmin = currentRoles.Contains("Admin"); 
            bool isModerator = currentRoles.Contains("Moderator"); 
            
            // Users can only edit themselves
            if (!isAdmin && !isModerator && TargetUser.Id != currentUser.Id) 
                return RedirectToPage("/AccessDenied"); 
            
            // Moderators cannot edit Admins
            if (isModerator && targetRoles.Contains("Admin")) 
                return RedirectToPage("/AccessDenied"); 
            
            // Moderators cannot edit other Moderators (unless it's themselves)
            if (isModerator && targetRoles.Contains("Moderator") && TargetUser.Id != currentUser.Id) 
                return RedirectToPage("/AccessDenied"); 

            // Apply updates to TargetUser
            TargetUser.DisplayName = Input.DisplayName; 
            TargetUser.Description = Input.Description; 
            TargetUser.MemberTitle = Input.MemberTitle; 
            
            // Email change (Admins can change anyone's email, moderators only their own)
            if (Input.Email != TargetUser.Email) 
            { 
                if (!isAdmin && TargetUser.Id != currentUser.Id) 
                { 
                    ModelState.AddModelError("", "You cannot change another user's email.");

                    Input.ProfileUrl = string.IsNullOrWhiteSpace(TargetUser.ProfileUrl) ? "/assets/images/avatars/Anonymous.png" : TargetUser.ProfileUrl;
                    return Page(); 
                } 
                
                var emailResult = await _userManager.SetEmailAsync(TargetUser, Input.Email); 
                
                if (!emailResult.Succeeded) 
                { 
                    foreach (var e in emailResult.Errors) 
                        ModelState.AddModelError(string.Empty, e.Description);
                    Input.ProfileUrl = string.IsNullOrWhiteSpace(TargetUser.ProfileUrl) ? "/assets/images/avatars/Anonymous.png" : TargetUser.ProfileUrl;
                    return Page();
                } 
            }

            if (Input.RemovePhoto)
            {
                if (!string.IsNullOrWhiteSpace(TargetUser.ProfileUrl) && TargetUser.ProfileUrl.StartsWith("/uploads/"))
                {
                    var oldFilePath = Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot",
                        TargetUser.ProfileUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                    if (System.IO.File.Exists(oldFilePath))
                        System.IO.File.Delete(oldFilePath);
                }

                TargetUser.ProfileUrl = "/assets/images/avatars/Anonymous.png";
            }

            if (Input.ProfilePhoto != null && Input.ProfilePhoto.Length > 0)
            {
                var oldProfileUrl = TargetUser.ProfileUrl;
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
                var extension = Path.GetExtension(Input.ProfilePhoto.FileName).ToLower();

                if (!allowedExtensions.Contains(extension))
                {
                    Input.ProfileUrl = oldProfileUrl;
                    ModelState.AddModelError(string.Empty, "Only JPG, .JPEG, PNG, GIF, or WEBP images are allowed.");
                    return Page();
                }

                if (Input.ProfilePhoto.Length > 2 * 1024 * 1024) // 2megabytes
                {
                    Input.ProfileUrl = oldProfileUrl;
                    ModelState.AddModelError(string.Empty, "Image must be less than 2MB.");
                    return Page();
                }
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "profiles", TargetUser.Id);
                Directory.CreateDirectory(uploadsFolder);

                var filename = Guid.NewGuid() + Path.GetExtension(Input.ProfilePhoto.FileName);
                var filepath = Path.Combine(uploadsFolder, filename);

                using var stream = new FileStream(filepath, FileMode.Create);
                await Input.ProfilePhoto.CopyToAsync(stream);

                TargetUser.ProfileUrl = $"/uploads/profiles/{TargetUser.Id}/{filename}";

                DeleteOldProfileImage(oldProfileUrl);
            }
            
            await _userManager.UpdateAsync(TargetUser);
            return RedirectToPage();
        }

        private void DeleteOldProfileImage(string? oldProfileUrl)
        {
            if (string.IsNullOrWhiteSpace(oldProfileUrl))
                return;
    
            if (!oldProfileUrl.StartsWith("/uploads/"))
                return;

            var oldFilePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                oldProfileUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            if (System.IO.File.Exists(oldFilePath))
                System.IO.File.Delete(oldFilePath);
        }
    }
}

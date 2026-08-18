// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using SS_Website.Areas.Identity.Data;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;

namespace SS_Website.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<SS_WebsiteUser> _signInManager;
        private readonly UserManager<SS_WebsiteUser> _userManager;
        private readonly IUserStore<SS_WebsiteUser> _userStore;
        private readonly IUserEmailStore<SS_WebsiteUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;
        private readonly RoleManager<IdentityRole> _roleManager;

        public RegisterModel(
            UserManager<SS_WebsiteUser> userManager,
            IUserStore<SS_WebsiteUser> userStore,
            SignInManager<SS_WebsiteUser> signInManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _emailSender = emailSender;
            _roleManager = roleManager;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [DataType(DataType.Password)]
            [Display(Name = "Confirm Password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; }

            /// <summary>
            /// My additions
            /// </summary>

            [Display(Name = "Description")]
            public string Description { get; set; } 

            [Required]
            [UnicodeName(ErrorMessage = "Display name may only contain letters, numbers, and spaces.")]
            [Display(Name = "Display Name")]
            public string DisplayName { get; set; } = string.Empty;

            public string ProfileUrl { get; set; }
            public IFormFile ProfilePhoto { get; set; }
        }
        public class UnicodeNameAttribute : ValidationAttribute
        {
            protected override ValidationResult IsValid(object value, ValidationContext context) //For the display name
            {
                var input = (string) value;

                if (string.IsNullOrWhiteSpace(input)) // If true, the [Required] attribute will handle this case.
                    return ValidationResult.Success; // If false, it goes to foreach loop to check for invalid characters. 

                foreach (var c in input)
                {
                    if (!(char.IsLetter(c) || char.IsDigit(c) || c == ' '))
                        return new ValidationResult(ErrorMessage);
                } // this makes sure that the display name only contains letters, numbers, and spaces.

                return ValidationResult.Success;
            }
        }   

        public static string NormalizeName(string input) // This method normalizes the display name by removing diacritics and converting it to lowercase, which helps in ensuring uniqueness and consistency in usernames.
        {
            if (string.IsNullOrWhiteSpace(input)) // If null, then 
                return null;

            var normalized = input
                .Trim()
                .ToLowerInvariant()
                .Normalize(NormalizationForm.FormD);

            var sb = new StringBuilder();

            foreach (var c in normalized)
            {
                if (Char.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c); // This removes diacritics
            }

            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            if (ModelState.IsValid)
            {
                var userName = NormalizeName(Input.DisplayName);
                var user = new SS_WebsiteUser
                {
                    DisplayName = Input.DisplayName.Trim(),
                    UserName = userName.Replace(" ", "_"),
                    Email = Input.Email,
                    Description = Input.Description,

                    JoinDate = DateTime.UtcNow,
                    PostCount = 0,
                    ReplyCount = 0,
                    Reputation = 0,
                    ProfileUrl = "/assets/images/avatars/Anonymous.png",
                    MemberTitle = string.Empty
                };

                await _userStore.SetUserNameAsync(user, user.UserName, CancellationToken.None);
                await _emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);
                var result = await _userManager.CreateAsync(user, Input.Password);
                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors)
                    {
                        if (error.Code == "DuplicateUserName")
                        {
                            // Add custom message to appear in the validation summary
                            ModelState.AddModelError(string.Empty, "That display name cannot be used anymore. Please choose another.");
                        }
                        else
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                        }
                    }

                    return Page();
                }
                if (result.Succeeded)
                {
                    _logger.LogInformation("User created a new account with password.");
                    if (!await _roleManager.RoleExistsAsync("User"))
                    {
                        await _roleManager.CreateAsync(new IdentityRole("User"));
                    }
                    await _userManager.AddToRoleAsync(user, "User");

                    if (Input.ProfilePhoto != null && Input.ProfilePhoto.Length > 0)
                    {
                        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
                        var extension = Path.GetExtension(Input.ProfilePhoto.FileName).ToLower();

                        if (!allowedExtensions.Contains(extension))
                        {
                            ModelState.AddModelError(string.Empty, "Only JPG, .JPEG, PNG, GIF, or WEBP images are allowed.");
                            return Page();
                        }

                        if (Input.ProfilePhoto.Length > 2 * 1024 * 1024) // 2megabytes
                        {
                            ModelState.AddModelError(string.Empty, "Image must be less than 2MB.");
                            return Page();
                        }
                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "profiles", user.Id);
                        Directory.CreateDirectory(uploadsFolder);

                        var filename = Guid.NewGuid() + Path.GetExtension(Input.ProfilePhoto.FileName);
                        var filepath = Path.Combine(uploadsFolder, filename);

                        using var stream = new FileStream(filepath, FileMode.Create);
                        await Input.ProfilePhoto.CopyToAsync(stream);

                        user.ProfileUrl = $"/uploads/profiles/{user.Id}/{filename}";
                        await _userManager.UpdateAsync(user);
                    }

                    var userId = await _userManager.GetUserIdAsync(user);
                    var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                    code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                    var callbackUrl = Url.Page(
                        "/Account/ConfirmEmail",
                        pageHandler: null,
                        values: new { area = "Identity", userId, code, returnUrl },
                        protocol: Request.Scheme);

                    await _emailSender.SendEmailAsync(Input.Email, "Confirm your email",
                        $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");

                    if (_userManager.Options.SignIn.RequireConfirmedAccount)
                    {
                        return RedirectToPage("RegisterConfirmation", new { email = Input.Email, returnUrl });
                    }
                    else
                    {
                        await _signInManager.SignInAsync(user, isPersistent: false);
                        return LocalRedirect(returnUrl);
                    }
                }
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
                
            // If we got this far, something failed, redisplay form
            return Page();
        }

        private IUserEmailStore<SS_WebsiteUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<SS_WebsiteUser>)_userStore;
        }
    }
}

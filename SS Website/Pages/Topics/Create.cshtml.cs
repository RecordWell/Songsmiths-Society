using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using SS_Website.Areas.Identity.Data;
using SS_Website.Models;
using SS_Website.Models.ViewModels;
using SS_Website.Services;

namespace SS_Website.Pages.Topics
{
    [Authorize]
    public class CreateModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<SS_WebsiteUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public CreateModel(ApplicationDbContext context, UserManager<SS_WebsiteUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        [BindProperty]
        public CreateTopicViewModel Input { get; set; } = new();

        public List<TagModel> Tags { get; set; } = new();

        public async Task<IActionResult> OnGetAsync()
        {
            var generalTag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == "General Discussion"); 
            if (generalTag != null) 
            { 
                Input.TagId = generalTag.Id; 
            }
            Tags = _context.Tags.ToList(); // Load tags for dropdown
            return Page();
        }

        public async Task<IActionResult> OnPost()
        {
            if (!ModelState.IsValid)
            {
                Tags = _context.Tags.ToList(); // Reload tags for dropdown
                return Page();
            }

            var selectedTag = await _context.Tags.FindAsync(Input.TagId); // Validate the selected tag
            if (selectedTag == null)
            {
                ViewData["OldContent"] = Input.Content;
                TempData["ErrorMessage"] = "Invalid tag selected";
                Tags = _context.Tags.ToList(); 
                return Page();
            } // Usually never hits because of the dropdown, but just in case someone tries to forge a request

            if (selectedTag.Name == "Announcement" && !User.IsInRole("Admin") && !User.IsInRole("Moderator"))
            {
                ViewData["OldContent"] = Input.Content;
                TempData["ErrorMessage"] = "Only moderators and administrators can select the \"Announcement\" tag.";
                Tags = _context.Tags.ToList(); 
                return Page();
            } // Enforce Announcement tag restriction

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            if (Input.Attachments != null)
            {
                if (Input.Attachments.Count > 2 && !User.IsInRole("Admin") && !User.IsInRole("Moderator"))
                {
                    ViewData["OldContent"] = Input.Content;
                    TempData["ErrorMessage"] = "You are permitted to only put a maximum of 2 files.";
                    Tags = _context.Tags.ToList();
                    return Page();
                } // Enforce attachment count limit for regular users, but allow mods and admins to bypass it

                long maxFileSizeBytes = 7 * 1024 * 1024; // 7MB 

                foreach (var file in Input.Attachments)
                {
                    if (file.Length > maxFileSizeBytes)
                    {
                        ViewData["OldContent"] = Input.Content;
                        TempData["ErrorMessage"] = $"File '{file.FileName}' exceeds the 7MB size limit.";
                        Tags = _context.Tags.ToList();
                        return Page();
                    }

                    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var contentType = file.ContentType.ToLowerInvariant();

                    bool isJson = extension == ".json" && contentType == "application/json";
                    bool isAudio = contentType.StartsWith("audio/");

                    if (!isJson && !isAudio)
                    {
                        ViewData["OldContent"] = Input.Content;
                        TempData["ErrorMessage"] = $"File '{file.FileName}' is not a valid audio or JSON file.";
                        Tags = _context.Tags.ToList();
                        return Page();
                    }
                } // file validation loop, checks count, size, and type. If any file fails, it bounces back immediately with an error message and the old content so the user doesn't lose their work. Mods and admins can bypass the count limit but not the size or type limits.

                // If any of the files were bad, bounce them back right here BEFORE writing anything to the database
                if (!ModelState.IsValid)
                {
                    ViewData["OldContent"] = Input.Content;
                    Tags = _context.Tags.ToList(); // Crucial: Fixes page rendering crash
                    return Page();
                }
            }

            var topic = new TopicModel
            {
                Title = Input.Title,
                Content = Input.Content,
                TagId = Input.TagId,
                UserId = user.Id,
                CreatedAt = DateTime.UtcNow,
                EditedOn = DateTime.UtcNow,
                LastActivityAt = DateTime.UtcNow,
                Slug = SlugService.GenerateSlug(Input.Title)

            };
            _context.Topics.Add(topic);
            user.PostCount += 1;
            _context.SaveChanges();

            if (Input.Attachments != null)
            {
                var uploadPath = Path.Combine(_env.WebRootPath, "uploads", "topics", topic.Id.ToString());
                Directory.CreateDirectory(uploadPath);

                foreach (var file in Input.Attachments)
                {
                    if (file.Length > 0)
                    {
                        var filePath = Path.Combine(uploadPath, file.FileName);

                        using (var stream = new FileStream(filePath, FileMode.Create)) 
                        { 
                            await file.CopyToAsync(stream); 
                        }
                        _context.Add(new TopicAttachmentModel 
                        { 
                            TopicId = topic.Id, 
                            FileName = file.FileName, 
                            FilePath = $"/uploads/topics/{topic.Id}/{file.FileName}" 
                        });
                    }
                }
                _context.SaveChanges();
            } // Handle file uploads after topic is saved to ensure we have a topic ID to associate them with. Files are saved to wwwroot/uploads/topics/{topicId}/ and the file path stored in the database is relative to the web root for easy access.
            return Redirect($"/Post/{topic.Id}/{topic.Slug}");
        }
    }
}

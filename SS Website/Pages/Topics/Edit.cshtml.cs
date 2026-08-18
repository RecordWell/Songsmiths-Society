using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SS_Website.Models;
using SS_Website.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SS_Website.Pages.Topics
{
    public class EditModel : PageModel
    {
        private readonly SS_Website.Services.ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public EditModel(SS_Website.Services.ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [BindProperty]
        public TopicModel Topic { get; set; } = default!;
        [BindProperty]
        public List<IFormFile>? NewAttachments { get; set; }

        [BindProperty]
        public int? DeleteAttachmentId { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var topicmodel =  await _context.Topics.Include(t => t.TopicAttachments).FirstOrDefaultAsync(m => m.Id == id);
            if (topicmodel == null)
            {
                return NotFound();
            }
            Topic = topicmodel;
            ViewData["TagId"] = new SelectList(_context.Tags, "Id", "Name");
            ViewData["UserId"] = new SelectList(_context.Users, "Id", "Id");
            return Page();
        } // This OnGetAsync method is primarily for loading the edit page with the existing topic data and ensuring the user has the necessary information to make edits.

        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more information, see https://aka.ms/RazorPagesCRUD.
        public async Task<IActionResult> OnPostAsync()
        {
            if (Topic == null)
                return NotFound();

            var topic = await _context.Topics
                .Include(t => t.TopicAttachments)
                .FirstOrDefaultAsync(t => t.Id == Topic.Id); // Load the topic with its attachments

            if (topic == null)
                return NotFound();

            // Authorization
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isOwner = topic.UserId == userId;
            var isAdmin = User.IsInRole("Admin");
            var isMod = User.IsInRole("Moderator");

            if (!isOwner && !isAdmin && !isMod)
                return Forbid(); // Only the topic owner, admins, or moderators can edit

            if (DeleteAttachmentId.HasValue)
            { // Handle attachment deletion
                var attachment = await _context.TopicAttachments
                    .FirstOrDefaultAsync(a => a.Id == DeleteAttachmentId.Value);

                if (attachment != null)
                {
                    var fullPath = Path.Combine(_env.WebRootPath, attachment.FilePath.TrimStart('/'));

                    if (System.IO.File.Exists(fullPath))
                        System.IO.File.Delete(fullPath);

                    _context.TopicAttachments.Remove(attachment);
                    await _context.SaveChangesAsync();
                }

                return RedirectToPage(new { id = Topic.Id });
            }

            //Validate new attachments if any are uploaded
            if (NewAttachments != null && NewAttachments.Any())
            {
                int currentCount = topic.TopicAttachments?.Count ?? 0;
                int incomingCount = NewAttachments.Count;

                if (currentCount + incomingCount> 2 && !User.IsInRole("Admin") && !User.IsInRole("Moderator"))
                {
                    TempData["ErrorMessage"] = "You are permitted to only put a maximum of 2 files.";

                    RehydrateEditPageAsync(topic);
                    return Page();
                }

                foreach (var file in NewAttachments)
                {
                    // File Size Check (7MB limit)
                    if (file.Length > 7 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = $"File '{file.FileName}' exceeds the 7MB size limit.";
                        RehydrateEditPageAsync(topic);
                        return Page();
                    }

                    // File Type Check (Only JSON and Audio allowed)
                    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var contentType = file.ContentType.ToLowerInvariant();

                    bool isJson = extension == ".json" || contentType == "application/json";
                    bool isAudio = contentType.StartsWith("audio/") ||
                                   extension == ".mp3" || extension == ".wav" || extension == ".m4a" || extension == ".ogg";

                    if (!isJson && !isAudio)
                    {
                        TempData["ErrorMessage"] = $"File '{file.FileName}' is not a valid audio or JSON file.";
                        RehydrateEditPageAsync(topic);
                        return Page();
                    }
                }
            }

            ModelState.Remove("Topic.Tag");
            ModelState.Remove("Topic.UserId");
            ModelState.Remove("Topic.User");
            ModelState.Remove("Topic.Slug");

            if (!ModelState.IsValid)
            { // If validation fails, we need to re-hydrate the Topic model with critical fields that are not included in the form post
                var dbTopic = await _context.Topics
                .Include(t => t.TopicAttachments)
                .FirstOrDefaultAsync(t => t.Id == Topic.Id);

                if (dbTopic != null)
                {
                    Topic.UserId = dbTopic.UserId;
                    Topic.Slug = dbTopic.Slug;
                    
                    Topic.TopicAttachments = dbTopic.TopicAttachments;
                }

                // Re-hydrate the Tag selection dropdown so it renders correctly
                ViewData["TagId"] = new SelectList(_context.Tags, "Id", "Name", Topic.TagId);

                return Page();
            }

            // Update fields
            topic.Title = Topic.Title;
            topic.TagId = Topic.TagId;
            topic.Content = Topic.Content/* ?? "."*/; //not nullable
            topic.EditReason = Topic.EditReason/* ?? "No reason provided"*/; //not nullable 
            topic.EditedByUserId = userId;
            topic.EditedOn = DateTime.UtcNow;
            topic.Slug = SlugService.GenerateSlug(topic.Title);

            await _context.SaveChangesAsync();

            if (NewAttachments != null) // Execute file uploads if there are any new attachments provided in the form post
            {
                var uploadPath = Path.Combine(_env.WebRootPath, "uploads", "topics", Topic.Id.ToString());
                Directory.CreateDirectory(uploadPath);

                foreach (var file in NewAttachments)
                {
                    if (file.Length > 0)
                    {
                        var uniqueName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                        var filePath = Path.Combine(uploadPath, uniqueName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        _context.TopicAttachments.Add(new TopicAttachmentModel
                        {
                            TopicId = Topic.Id,
                            FileName = file.FileName,
                            FilePath = $"/uploads/topics/{Topic.Id}/{uniqueName}"
                        });
                    }
                }
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("/Post", new { id = topic.Id, slug = topic.Slug});
        }
        private void RehydrateEditPageAsync(TopicModel dbTopic)
        {
            // Restore critical track-keeping missing from the posted form body
            Topic.UserId = dbTopic.UserId;
            Topic.Slug = dbTopic.Slug;
            Topic.TopicAttachments = dbTopic.TopicAttachments;

            // Re-populate selection lists
            ViewData["TagId"] = new SelectList(_context.Tags, "Id", "Name", Topic.TagId);
            ViewData["UserId"] = new SelectList(_context.Users, "Id", "Id", Topic.UserId);
        }
    }
}

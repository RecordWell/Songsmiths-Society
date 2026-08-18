using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.EntityFrameworkCore;
using SS_Website.Models;
using SS_Website.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SS_Website.Pages.Replies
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
        public ReplyModel? Reply { get; set; } = null!; 
        [BindProperty]
        public List<IFormFile>? ReplyAttachments { get; set; }
        [BindProperty]
        public int? DeleteReplyAttachmentId { get; set; }


        public async Task<IActionResult> OnGetAsync(int? id)
        {
            Reply = await _context.Reply.Include(r => r.Attachments).FirstOrDefaultAsync(r => r.Id == id); // Load reply with attachments

            if (Reply == null)
                return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier); // Get current user's ID for authorization check
            var isOwner = Reply.UserId == userId; // Check if the current user is the owner of the reply
            var isAdmin = User.IsInRole("Admin"); // Check if the current user is an admin
            var isMod = User.IsInRole("Moderator"); // Check if the current user is a moderator

            if (!isOwner && !isAdmin && !isMod) 
                return Forbid();// If the user is not the owner, admin, or moderator, deny access

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (Reply == null)
                return NotFound();

            var reply = _context.Reply.Include(r => r.Topic).FirstOrDefault(r => r.Id == Reply.Id);// Load the reply with its associated topic for authorization and redirection purposes

            if (reply == null)
                return NotFound();

            // Authorization
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isOwner = reply.UserId == userId;
            var isAdmin = User.IsInRole("Admin");
            var isMod = User.IsInRole("Moderator");

            if (!isOwner && !isAdmin && !isMod)
                return Forbid();

            if (ReplyAttachments != null && ReplyAttachments.Any()) // Validation checks for new attachments being uploaded
            {
                int currentCount = reply.Attachments?.Count ?? 0;
                int incomingCount = ReplyAttachments.Count;

                // Quantity Cap Check
                if (currentCount + incomingCount > 2 && !isAdmin && !isMod)
                {
                    TempData["ErrorMessage"] = $"This reply already has {currentCount} attachment(s). " +
                                               $"Adding {incomingCount} more would exceed the limit of 2 total files allowed.";

                    RehydratePage(reply);
                    return Page();
                }

                // Individual File Rules (Size & Extension Check)
                foreach (var file in ReplyAttachments)
                {
                    if (file.Length > 7 * 1024 * 1024) // 7MB limit
                    {
                        TempData["ErrorMessage"] = $"File '{file.FileName}' exceeds the 7MB size limit.";
                        RehydratePage(reply);
                        return Page();
                    }

                    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var contentType = file.ContentType.ToLowerInvariant();

                    bool isJson = extension == ".json" || contentType == "application/json";
                    bool isAudio = contentType.StartsWith("audio/") ||
                                   extension == ".mp3" || extension == ".wav" || extension == ".m4a" || extension == ".ogg";

                    // Reject files that are neither valid audio nor JSON formats
                    if (!isJson && !isAudio)
                    {
                        TempData["ErrorMessage"] = $"File '{file.FileName}' is not a valid audio or JSON file.";
                        RehydratePage(reply);
                        return Page();
                    }
                }
            }

            if (DeleteReplyAttachmentId.HasValue)
            {
                var attachment = await _context.ReplyAttachments
                    .FirstOrDefaultAsync(a => a.Id == DeleteReplyAttachmentId.Value);

                if (attachment != null)
                {
                    var fullPath = Path.Combine(_env.WebRootPath, attachment.FilePath.TrimStart('/'));

                    if (System.IO.File.Exists(fullPath))
                        System.IO.File.Delete(fullPath);

                    _context.ReplyAttachments.Remove(attachment);
                    await _context.SaveChangesAsync();
                } 

                return RedirectToPage(new { id = Reply.Id });
            }

            ModelState.Remove("Reply.User");
            ModelState.Remove("Reply.UserId");
            ModelState.Remove("Reply.Topic");
            
            if (!ModelState.IsValid)
            {
                RehydratePage(reply);
                return Page();
            }

            // Update fields
            reply.Content = Reply.Content ?? ".";
            reply.EditReason = Reply.EditReason ?? "No reason provided";
            reply.EditedByUserId = userId;
            reply.UpdatedOn = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            
            if (ReplyAttachments != null && ReplyAttachments.Any()) // execution of file upload logic if new attachments are included in the edit form submission
            {
                var uploadPath = Path.Combine(_env.WebRootPath, "uploads", "replies", Reply.Id.ToString());
                Directory.CreateDirectory(uploadPath);

                foreach (var file in ReplyAttachments)
                {
                    if (file.Length > 0)
                    {
                        var uniqueName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                        var filePath = Path.Combine(uploadPath, uniqueName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        _context.ReplyAttachments.Add(new ReplyAttachmentModel
                        {
                            ReplyId = Reply.Id,
                            FileName = file.FileName,
                            FilePath = $"/uploads/replies/{Reply.Id}/{uniqueName}"
                        });
                    }
                }

                await _context.SaveChangesAsync();
            }
            return RedirectToPage("/Post", new { id = reply.TopicId, slug = reply.Topic?.Slug });
        }

        private void RehydratePage(ReplyModel reply)
        {
            Reply!.Topic = reply.Topic;
            Reply.TopicId = reply.TopicId;
            Reply.UserId = reply.UserId;
            Reply.Attachments = reply.Attachments ?? new List<ReplyAttachmentModel>();
        } // This helper method is used to restore the necessary navigation properties and collections on the Reply model when returning to the page after a validation failure, ensuring that the page can render correctly with all required data.
    }
}

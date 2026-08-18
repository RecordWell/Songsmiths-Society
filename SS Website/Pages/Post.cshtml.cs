using Markdig;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS_Website.Areas.Identity.Data;
using SS_Website.Models;
using SS_Website.Services;
using System.Security.Claims;
using System.Text.RegularExpressions;
using static SS_Website.Models.ReportModel;

namespace SS_Website.Pages
{
    [AllowAnonymous]
    public class PostModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<SS_WebsiteUser> _userManager;
        private readonly IWebHostEnvironment _env;
        private readonly NotificationService _notifs;

        public PostModel(ApplicationDbContext context, UserManager<SS_WebsiteUser> userManager, IWebHostEnvironment env, NotificationService notifs)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
            _notifs = notifs;
        }

        public TopicModel Topic { get; set; } = null!; 

        [BindProperty]
        public int TopicId { get; set; }
        [BindProperty]
        public int? ReplyId { get; set; }
        [BindProperty]
        public List<IFormFile>? ReplyAttachments { get; set; }

        [BindProperty]
        public string ReplyContent { get; set; } = string.Empty;
        public List<ReplyModel> FilteredReplies { get; set; } = new();

        #region OnGetAsync
        public async Task<IActionResult> OnGetAsync(int id, string? slug)
        {
            var topic = await _context.Topics
                .Include(t => t.User)
                .Include(t => t.Tag)
                .Include(t => t.TopicAttachments)
                .Include(t => t.Replies).ThenInclude(r => r.User)
                .Include(t => t.Replies).ThenInclude(r => r.Attachments)
                .Include(t => t.Replies).ThenInclude(r => r.ReplyVotes)
                .Include(t => t.TopicVotes)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (topic == null)
                return NotFound();

            if (topic.IsDeleted)
            {
                if (User.IsInRole("Moderator") || User.IsInRole("Admin"))
                    return RedirectToPage("/Moderator/DeletedPosts");

                return RedirectToPage("/Index");
            }

            Topic = topic; // Keep the original tracked object untouched!

            // 2. Populate your new view property instead of overwriting Topic.Replies
            if (!User.IsInRole("Moderator") && !User.IsInRole("Admin"))
            {
                FilteredReplies = Topic.Replies
                    .Where(r => !r.IsDeleted)
                    .OrderBy(r => r.CreatedAt)
                    .ToList();
            }
            else
            {
                FilteredReplies = Topic.Replies
                    .OrderBy(r => r.CreatedAt)
                    .ToList();
            }

            // 3. This will now save the ViewCount update flawlessly without crashing!
            var cookieKey = $"viewed_post_{id}";
            if (!Request.Cookies.ContainsKey(cookieKey))
            {
                Topic.ViewCount++;
                await _context.SaveChangesAsync();

                Response.Cookies.Append(cookieKey, "1", new CookieOptions
                {
                    Expires = DateTime.UtcNow.AddMinutes(30),
                    HttpOnly = false,
                    Secure = true,
                    SameSite = SameSiteMode.Lax
                });
            }
            return Page();
        }
        #endregion

        #region OnPostAsync
        public async Task<IActionResult> OnPostAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Unauthorized(); // This should never happen due to the [Authorize] attribute

            var topic = await _context.Topics.FirstOrDefaultAsync(t => t.Id == id);
            if (topic == null)
                return NotFound(); // Topic must exist to reply to it

            if (topic.IsLocked && !User.IsInRole("Moderator") && !User.IsInRole("Admin"))
            {
                TempData["ErrorMessage"] = "This topic is locked and cannot be replied to";
                return RedirectToPage("/Post", new { id = id, slug = topic.Slug });
            }// Mods and Admins can still reply to locked topics for moderation purposes, but regular users cannot.

            if (string.IsNullOrWhiteSpace(ReplyContent))
            {
                //ModelState.AddModelError("ReplyContent", "Reply cannot be empty."); [unused now]
                TempData["ErrorMessage"] = "Reply cannot be empty.";
                return RedirectToPage("/Post", null, new { id = id, slug = topic.Slug }, "replyForm");
            }

            if (ReplyAttachments != null && ReplyAttachments.Any())
            {
                //  Quantity Cap Check: Max 2 attachments per reply for regular users
                // (Staff members Admin and Moderator bypass this rule)
                if (ReplyAttachments.Count > 2 && !User.IsInRole("Admin") && !User.IsInRole("Moderator"))
                {
                    TempData["OldContent"] = ReplyContent; // Keeps their typed text from disappearing
                    TempData["ErrorMessage"] = "Replies are limited to a maximum of 2 total attachments.";

                    return RedirectToPage("/Post", null, new { id = id, slug = topic.Slug }, "replyForm");
                }

                long maxFileSizeBytes = 7 * 1024 * 1024; // 7 MB

                foreach (var file in ReplyAttachments)
                {
                    // 2. Validate File Size
                    if (file.Length > maxFileSizeBytes)
                    {
                        TempData["OldContent"] = ReplyContent;
                        TempData["ErrorMessage"] = $"File '{file.FileName}' exceeds the 7MB size limit.";
                        return RedirectToPage("/Post", null, new { id = id, slug = topic.Slug }, "replyForm");
                    }

                    // 3. Validate File Type
                    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var contentType = file.ContentType.ToLowerInvariant();

                    bool isJson = extension == ".json" || contentType == "application/json";
                    bool isAudio = contentType.StartsWith("audio/") ||
                                   extension == ".mp3" || extension == ".wav" || extension == ".m4a" || extension == ".ogg";

                    if (!isJson && !isAudio)
                    {
                        TempData["OldContent"] = ReplyContent;
                        TempData["ErrorMessage"] = $"File '{file.FileName}' is not a valid audio or JSON file.";
                        return RedirectToPage("/Post", null, new { id = id, slug = topic.Slug }, "replyForm");
                    }
                }
            }

            var reply = new ReplyModel
            {
                TopicId = topic.Id,
                UserId = user.Id,
                Content = ReplyContent,
                CreatedAt = DateTime.UtcNow
            };

            user.ReplyCount += 1;

            topic.LastActivityAt = DateTime.UtcNow;

            _context.Reply.Add(reply);
            await _context.SaveChangesAsync();


            if (ReplyAttachments != null && ReplyAttachments.Any()) //executes if there are attachments to process, otherwise skips to mentions and notifications to save resources and time when not needed
            {
                var uploadPath = Path.Combine(_env.WebRootPath, "uploads", "replies", reply.Id.ToString());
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
                            ReplyId = reply.Id,
                            FileName = file.FileName,
                            FilePath = $"/uploads/replies/{reply.Id}/{uniqueName}"
                        });
                    }
                }
                await _context.SaveChangesAsync();
            }

            var matches = Regex.Matches(ReplyContent, @"@([A-Za-z0-9_]+)"); // Extract mentioned usernames using regex, example @Username123

            foreach (Match match in matches)
            {
                var username = match.Groups[1].Value; // Get the username without the @ symbol, in the @"@([A-Za-z0-9_]+)", the parentheses create a capture group for the username which can be accessed with Groups[1]

                var mentionedUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserName == username); 

                if (mentionedUser == null)
                    continue; // ignore invalid usernames to pprevent notifying non-existent users

                
                if (mentionedUser.Id == user.Id)
                    continue; // prevent selfmentions and creating unnecessary notifications for yourself 

                await _notifs.NotifyAsync(
                    mentionedUser.Id,
                    $"{user.DisplayName} mentioned you in a reply",
                    $"/Post/{topic.Id}/{topic.Slug}?reply={reply.Id}",
                    NotificationType.Mention
                ); //notifying the mentioned user with a link to the specific reply where they were mentioned, and categorizing it as a Mention type notification for better organization and potential future filtering by notification type.
            }

            if (topic.UserId != user.Id)
            {
                // Get all distinct users who replied to this topic
                var users = await _context.Reply
                    .Where(r => r.TopicId == topic.Id && r.UserId != topic.UserId)
                    .Select(r => r.User!.DisplayName)
                    .Distinct()
                    .ToListAsync(); // Remove the current replier
                
                users.Remove(user.DisplayName); // Build grouped message
                
                string message; 
                
                if (users.Count == 0) 
                { 
                    message = $"{user.DisplayName} replied to your topic \"{topic.Title}\""; 
                } 
                else 
                {
                    message = $"{users[0]} and {users.Count} others replied to your topic \"{topic.Title}\"";
                } // This creates a notification message that includes the first replier's display name and the count of other repliers.

                // Check if a notification for this topic already exists
                var existingNotif = await _context.Notifications
                    .Where(n => n.UserId == topic.UserId
                             && n.Type == NotificationType.Reply
                             && n.Link == $"/Post/{topic.Id}/{topic.Slug}")
                    .OrderByDescending(n => n.CreatedAt)
                    .FirstOrDefaultAsync();

                if (existingNotif != null)
                {
                    // Update the existing notification
                    existingNotif.Message = message;
                    existingNotif.CreatedAt = DateTime.UtcNow;
                    existingNotif.IsRead = false;
                }
                else
                {
                    // Create a new notification
                    await _notifs.NotifyAsync(
                        topic.UserId,
                        message,
                        $"/Post/{topic.Id}/{topic.Slug}",
                        NotificationType.Reply
                    );
                }
                await _context.SaveChangesAsync();
            }

            await _context.SaveChangesAsync();
            return Redirect($"/Post/{id}/{topic.Slug}");
        }
        #endregion

        #region TogglePin
        public async Task<IActionResult> OnPostTogglePinAsync(int id)
        {
            var topic = await _context.Topics.FindAsync(id);
            if (topic == null)
                return NotFound();

            topic.IsPinned = !topic.IsPinned;
            await _context.SaveChangesAsync();

            return RedirectToPage("/Post", new { id = topic.Id, slug = topic.Slug });
        } // This method allows moderators or admins to toggle the pinned status of a topic.
        #endregion

        #region RenderContent
        public string RenderContent(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return string.Empty;

            // Build markdown pipeline
            var pipeline = new MarkdownPipelineBuilder()
                .UseAdvancedExtensions()
                .UseSoftlineBreakAsHardlineBreak()
                .Build();

            // Convert markdown to HTML
            string html = Markdown.ToHtml(content, pipeline);

            // mention highlighting
            html = Regex.Replace(
                html,
                @"@([A-Za-z0-9_]+)",
                match =>
                {
                    var username = match.Groups[1].Value;

                    // Look up the user
                    var user = _context.Users.FirstOrDefault(u => u.UserName == username);
                    if (user == null)
                        return match.Value; // Leave @username unchanged

                    var display = user.DisplayName;

                    return $"<a href=\"/Profile/{username}\" class=\"mention\">@{display}</a>";
                }
            ); // This regex finds all occurrences of @username, checks if the username exists in the database, and replaces it with a link to the user's profile using their display name. If the username doesn't exist, it leaves the text unchanged.

            // Auto-embed images (apply to the same html)
            // Clean up URLs that are trapped inside existing link tags
            html = Regex.Replace(html, @"<a\s+[^>]*href=[""'](https?:\/\/[^""'>\s]+\.(?:png|jpg|jpeg|gif|webp))[""'][^>]*>.*?<\/a>",
                "<img src=\"$1\" style=\"max-width: 800px; max-height: 600px;\" class=\"img-fluid rounded mt-2\" />",
                RegexOptions.IgnoreCase); //Regex written by Gemini so be wary

            // Catch any remaining pure, plain-text URLs
            var standaloneRegex = new Regex(@"(?<!src=[""']|href=[""'])(https?:\/\/[^""'>\s]+\.(?:png|jpg|jpeg|gif|webp))\b", RegexOptions.IgnoreCase);
            html = standaloneRegex.Replace(html, "<img src=\"$1\" style=\"max-width: 800px; max-height: 600px;\" class=\"img-fluid rounded mt-2\" />");
            return html; //Regex also written by gemini so be wary
        }
        #endregion

        #region TopicLike
        public async Task<IActionResult> OnPostLikeAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized(); // This should never happen due to the [Authorize] attribute

            var topic = await _context.Topics
                .Include(t => t.TopicVotes)
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id); // We need to include the User to update their reputation and the TopicVotes to check if the user has already voted on this topic.

            if (topic == null) return NotFound();

            var author = topic.User!; // The author of the topic, whose reputation we will update based on the vote. We can safely assume this is not null because a topic must have an author.
            var vote = topic.TopicVotes.FirstOrDefault(v => v.UserId == user.Id);// Check if the user has already voted on this topic. If vote is null, they haven't voted yet. If it's not null, we will toggle their existing vote.

            if (vote == null) // User has not voted yet, so we create a new like vote
            {
                vote = new TopicVoteModel { TopicId = id, UserId = user.Id, Value = 1 };
                topic.TopicVotes.Add(vote);
                author.Reputation += 1;
            } 
            else if (vote.Value == 1) // If the user has already liked the topic, so we remove their like if they decide to click like again
            {
                vote.Value = 0;
                author.Reputation -= 1;
            }
            else if (vote.Value == -1) // If the user had previously disliked the topic and now clicks like, we change their vote to like and adjust reputation accordingly (removing the dislike penalty and adding the like bonus)
            {
                vote.Value = 1;
                author.Reputation += 2;
            }
            else // Back to start 
            {
                vote.Value = 1;
                author.Reputation += 1;
            }

            await _context.SaveChangesAsync();

            return new JsonResult(new
            {
                score = topic.Score,
                userVote = vote.Value
            }); // See function voteTopic(type) in site.js for how the frontend handles the JSON response to update the UI accordingly without needing a full page refresh.
        }
        #endregion

        #region TopicDislike
        public async Task<IActionResult> OnPostDislikeAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var topic = await _context.Topics
                .Include(t => t.TopicVotes)
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (topic == null) return NotFound();

            var author = topic.User!;
            var vote = topic.TopicVotes.FirstOrDefault(v => v.UserId == user.Id);

            if (vote == null)
            {
                vote = new TopicVoteModel { TopicId = id, UserId = user.Id, Value = -1 };
                topic.TopicVotes.Add(vote);
                author.Reputation -= 1;
            }
            else if (vote.Value == -1)
            {
                vote.Value = 0;
                author.Reputation += 1;
            }
            else if (vote.Value == 1)
            {
                vote.Value = -1;
                author.Reputation -= 2;
            }
            else
            {
                vote.Value = -1;
                author.Reputation -= 1;
            }

            await _context.SaveChangesAsync();

            return new JsonResult(new
            {
                score = topic.Score,
                userVote = vote.Value
            });
        } // Same logic as the like method but inverted for dislikes, allowing users to toggle their dislike and switch between like and dislike while properly updating the author's reputation based on the user's actions.
        #endregion

        // The like and dislike methods for replies follow the same logic as the topic voting methods.
        #region ReplyLike
        public async Task<IActionResult> OnPostReplyLikeAsync(int replyId, int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var reply = await _context.Reply
                .Include(r => r.ReplyVotes)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == replyId);

            if (reply == null) 
                return NotFound();

            var author = reply.User;

            if (author == null)
                return NotFound();

            var vote = reply.ReplyVotes.FirstOrDefault(v => v.UserId == user.Id);

            if (vote == null)
            {
                vote = new ReplyVoteModel { ReplyId = replyId, UserId = user.Id, Value = 1 };
                reply.ReplyVotes.Add(vote);
                author.Reputation += 1;
            }
            else if (vote.Value == 1)
            {
                vote.Value = 0;
                author.Reputation -= 1;
            }
            else if (vote.Value == -1)
            {
                vote.Value = 1;
                author.Reputation += 2;
            }
            else
            {
                vote.Value = 1;
                author.Reputation += 1;
            }

            await _context.SaveChangesAsync();

            return new JsonResult(new
            {
                score = reply.Score,
                userVote = vote.Value
            });
        }
        #endregion

        #region ReplyDislike
        public async Task<IActionResult> OnPostReplyDislikeAsync(int replyId, int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var reply = await _context.Reply
                .Include(r => r.ReplyVotes)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == replyId);

            if (reply == null) return NotFound();

            var author = reply.User;

            if (author == null)
                return NotFound();

            var vote = reply.ReplyVotes.FirstOrDefault(v => v.UserId == user.Id);

            if (vote == null)
            {
                vote = new ReplyVoteModel { ReplyId = replyId, UserId = user.Id, Value = -1 };
                reply.ReplyVotes.Add(vote);
                author.Reputation -= 1;
            }
            else if (vote.Value == -1)
            {
                vote.Value = 0;
                author.Reputation += 1;
            }
            else if (vote.Value == 1)
            {
                vote.Value = -1;
                author.Reputation -= 2;
            }
            else
            {
                vote.Value = -1;
                author.Reputation -= 1;
            }

            await _context.SaveChangesAsync();

            return new JsonResult(new
            {
                score = reply.Score,
                userVote = vote.Value
            });
        }
        #endregion
        // No use in explaining further as they are essentially identical but operate on replies instead of topics.


        #region SoftDelete
        public async Task<IActionResult> OnPostSoftDeleteTopicAsync(int id)
        { // If the delete button is clicked for a topic, this is triggered.
            var userId = _userManager.GetUserId(User);
            var topic = await _context.Topics.FindAsync(id);

            if (topic == null)
                return NotFound();

            topic.IsDeleted = true;
            topic.DeletedOn = DateTime.UtcNow;
            topic.DeletedByUserId = userId;

            _context.Entry(topic).State = EntityState.Modified; /* This line explicitly marks the topic entity as modified, ensuring that Entity Framework Core tracks the changes to the IsDeleted, DeletedOn, and DeletedByUserId properties and includes them in the SQL UPDATE statement when SaveChangesAsync is called. This is necessary because we are not replacing the entire topic object but only updating specific properties, and without this line, EF Core might not detect that it needs to update the database record.*/

            await _context.SaveChangesAsync();

            return RedirectToPage("/Index");
        }
        public async Task<IActionResult> OnPostSoftDeleteReplyAsync(int replyId)
        {
            var userId = _userManager.GetUserId(User);
            var reply = await _context.Reply.FindAsync(replyId); // OLD: .Include(r => r.Topic).FirstOrDefaultAsync(r => r.Id == replyId);

            if (reply == null)
                return NotFound();

            var topicSlug = await _context.Topics
            .Where(t => t.Id == reply.TopicId)
            .Select(t => t.Slug)
            .FirstOrDefaultAsync(); // redirecting purposes

            reply.IsDeleted = true;
            reply.DeletedOn = DateTime.UtcNow;
            reply.DeletedByUserId = userId; 

            await _context.SaveChangesAsync();

            return RedirectToPage("/Post", new { id = reply.TopicId, slug = topicSlug }); 
        }
        #endregion

        public async Task<IActionResult> OnPostLockAsync(int id)
        {
            var topic = await _context.Topics.FindAsync(id);
            if (topic == null) return NotFound();

            topic.IsLocked = true;
            await _context.SaveChangesAsync();

            return RedirectToPage("/Post", new { id = id, slug = topic.Slug });
        } // This method allows moderators or admins to lock a topic.

        public async Task<IActionResult> OnPostUnlockAsync(int id)
        {
            var topic = await _context.Topics.FindAsync(id);
            if (topic == null) return NotFound();

            topic.IsLocked = false;
            await _context.SaveChangesAsync();

            return RedirectToPage("/Post", new { id = id, slug = topic.Slug });
        } // This method allows moderators or admins to unlock a topic.

        public async Task<IActionResult> OnPostReportAsync(int? TopicId, int? ReplyId, string Reason, string? CustomReason)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!; // Get the ID of the currently logged-in user to set as the ReporterId for the report. This assumes that the user is authenticated and that their ID is stored in the NameIdentifier claim, which is standard for ASP.NET Identity.

            var user = await _userManager.FindByIdAsync(userId); // Get the user object of the currently logged-in user for notification purposes. 

            string finalReason = Reason == "Other" && !string.IsNullOrWhiteSpace(CustomReason)
                ? CustomReason
                : Reason; // This checks if the selected reason is "Other" and if a custom reason has been provided.

            var report = new Report
            {
                ReporterId = userId,
                TopicId = TopicId,
                ReplyId = ReplyId,
                Reason = finalReason
            }; // Report Object

            // Just to prevent selfreporting, not needed at the moment as to allow delete post requests.
            /* if (TopicId != null)
            {
                var topic = await _context.Topic.FindAsync(TopicId);
                if (topic != null && topic.UserId == userId)
                    return Forbid();
            }

            if (ReplyId != null)
            {
                var reply = await _context.Reply.FindAsync(ReplyId);
                if (reply != null && reply.UserId == userId)
                    return Forbid();
            } */

            if (TopicId.HasValue)
            {
                var dbTopic = await _context.Topics.FindAsync(TopicId);
                if (dbTopic != null)
                {
                    report.Topic = dbTopic;   // This populates the Topic navigation property cleanly
                    report.TopicId = dbTopic.Id; // This sets the foreign key ID safely
                }
            } // This block checks if a TopicId was provided, and if so, it retrieves the corresponding topic from the database. If the topic exists, it assigns it to the report's Topic navigation property and also sets the TopicId foreign key. This ensures that both the navigation property and the foreign key are properly populated without risking null reference exceptions.

            _context.Reports.Add(report);
            await _context.SaveChangesAsync();

            var moderators = await _userManager.GetUsersInRoleAsync("Moderator");
            var admins = await _userManager.GetUsersInRoleAsync("Admin");

            var staff = moderators.Concat(admins).Distinct(); // Combine moderators and admins into a single list of staff members to notify about the new report.

            foreach (var users in staff)
            {
                await _notifs.NotifyAsync(
                    users.Id,
                    $"A new report has been submitted by {user?.DisplayName ?? "a user"}.",
                    "/Moderator/ReportList",
                    NotificationType.ReportUpdate
                );
            }
            return new StatusCodeResult(200);
        }

    }
}

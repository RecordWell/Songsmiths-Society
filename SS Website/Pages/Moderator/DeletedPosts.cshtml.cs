using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS_Website.Models;
using SS_Website.Services;

namespace SS_Website.Pages.Moderator
{
    [Authorize(Roles = "Admin,Moderator")]
    public class DeletedPostsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public DeletedPostsModel(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public List<TopicModel> DeletedTopics { get; set; } = new List<TopicModel>();
        public List<ReplyModel> DeletedReplies { get; set; } = new List<ReplyModel>();

        public async Task OnGetAsync()
        {
            DeletedTopics = await _context.Topics
                .Include(t => t.User)
                .Include(t => t.Tag)
                .Where(t => t.IsDeleted)
                .ToListAsync(); // Get all deleted topics with their associated user and tag information


            DeletedReplies = await _context.Reply
                .Include(r => r.User)
                .Include(r => r.Topic)
                    .ThenInclude(t => t!.Tag)
                .Where(r => r.IsDeleted)
                .ToListAsync(); // Get all deleted replies with their associated user and topic information
        }
        public string RemoveQuotedLines(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return string.Empty;

            var lines = content
                .Split('\n')
                .Where(line => !line.TrimStart().StartsWith(">"))
                .ToList();

            return string.Join("\n", lines).Trim();
        } // this method is used in the Razor page to remove quoted lines from the topic/reply content for better readability in the deleted posts list.

        #region Restore Topics and Replies
        public async Task<IActionResult> OnPostRestoreTopicAsync(int id)
        {
            var topic = await _context.Topics.FindAsync(id);
            if (topic == null) return NotFound();

            topic.IsDeleted = false;
            topic.DeletedOn = null;
            topic.DeletedByUserId = null;

            await _context.SaveChangesAsync();
            return RedirectToPage();
        } // this method is called when the moderator clicks the "Restore" button for a deleted topic. It sets the IsDeleted flag to false and clears the deletion metadata, effectively restoring the topic to its original state.
        public async Task<IActionResult> OnPostRestoreReplyAsync(int replyId)
        {
            var reply = await _context.Reply.FindAsync(replyId);
            if (reply == null) return NotFound();

            reply.IsDeleted = false;
            reply.DeletedOn = null;
            reply.DeletedByUserId = null;

            await _context.SaveChangesAsync();
            return RedirectToPage();
        } // same as above but for replies.
        #endregion

#region Hard Delete Topics
    public async Task<IActionResult> OnPostHardDeleteTopicAsync(int id)
    {
        var topic = await _context.Topics
            .Include(t => t.TopicAttachments)
            .Include(t => t.Replies)
            .ThenInclude(r => r.Attachments)
            .FirstOrDefaultAsync(t => t.Id == id); // Load the topic along with its attachments and replies (including their attachments) to ensure we can delete all related data and files.

            if (topic == null)
            return NotFound();

        
        foreach (var att in topic.TopicAttachments)
        {
            var path = Path.Combine(_env.WebRootPath, att.FilePath.TrimStart('/'));
            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }// Delete topic attachments

        var topicReports = _context.Reports.Where(r => r.TopicId == id); 
            _context.Reports.RemoveRange(topicReports); 

        var topicVotes = _context.TopicVote.Where(v => v.TopicId == id); 
            _context.TopicVote.RemoveRange(topicVotes); 
            // remove all reports and votes associated with the topic to maintain data integrity and prevent orphaned records in the database.
            
            
            foreach (var reply in topic.Replies) 
            {
                foreach (var att in reply.Attachments)
                {
                    var path = Path.Combine(_env.WebRootPath, att.FilePath.TrimStart('/'));
                    if (System.IO.File.Exists(path))
                        System.IO.File.Delete(path);
                }

                var replyVotes = _context.ReplyVote.Where(v => v.ReplyId == reply.Id); 
                _context.ReplyVote.RemoveRange(replyVotes); 

                var replyReports = _context.Reports.Where(r => r.ReplyId == reply.Id); 
                _context.Reports.RemoveRange(replyReports);
            }// Loop through each reply to delete their attachments, votes, and reports

        _context.Reply.RemoveRange(topic.Replies); // Remove all replies associated with the topic
        _context.Topics.Remove(topic); // Remove the topic itself

        await _context.SaveChangesAsync();

        return RedirectToPage("/Index");
    }
#endregion

#region Hard Delete Replies
        public async Task<IActionResult> OnPostHardDeleteReplyAsync(int replyId)
        {
            var reply = await _context.Reply
                .Include(r => r.Attachments)
                .Include(r => r.Topic)
                .FirstOrDefaultAsync(r => r.Id == replyId);

            if (reply == null)
                return NotFound();

            foreach (var att in reply.Attachments)
            {
                var path = Path.Combine(_env.WebRootPath, att.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(path))
                    System.IO.File.Delete(path);
            }

            var votes = _context.ReplyVote.Where(v => v.ReplyId == replyId);
            _context.ReplyVote.RemoveRange(votes);

            var reports = _context.Reports.Where(v => v.ReplyId == replyId);
            _context.Reports.RemoveRange(reports);

            _context.Reply.Remove(reply);
            await _context.SaveChangesAsync();

            if (reply.Topic == null || reply.Topic.IsDeleted)
            {
                return RedirectToPage("/Index"); 
            }

            return RedirectToPage("/Post", new { id = reply.TopicId, slug = reply.Topic.Slug });
        } // Same as above but for replies. After hard deleting a reply, it checks if the parent topic is deleted or not. If the topic is deleted, it redirects to the homepage since the topic page would no longer be accessible. If the topic is still active, it redirects back to the topic page where the reply was located 

        #endregion
    }
}

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SS_Website.Areas.Identity.Data;
using SS_Website.Models;
using System.Reflection.Emit;
using static SS_Website.Models.ReportModel;

namespace SS_Website.Services
{
    public class ApplicationDbContext : IdentityDbContext<SS_WebsiteUser>
    {
        public DbSet<ReplyModel> Reply { get; set; } = null!;
        public DbSet<ReplyVoteModel> ReplyVote { get; set; } = null!;
        public DbSet<TagModel> Tags { get; set; } = null!;
        public DbSet<TopicModel> Topics { get; set; } = null!;
        public DbSet<TopicVoteModel> TopicVote { get; set; } = null!; 
        public DbSet<Report> Reports { get; set; }
        public DbSet<TopicAttachmentModel> TopicAttachments { get; set; } = null!;
        public DbSet<ReplyAttachmentModel> ReplyAttachments { get; set; } = null!;
        public DbSet<Notification> Notifications { get; set; }

        // DBSets are used to represente tables in the database. Read https://entityframework.net/ef-dbset for more info.

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
        {
        } // The constructor takes DbContextOptions and passes it to the base IdentityDbContext constructor. This allows for configuration of the database connection and other options when setting up the ApplicationDbContext in Program.cs.

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            // Customize the ASP.NET Identity model and override the defaults if needed.
            // For example, you can rename the ASP.NET Identity table names and more.
            // Add your customizations after calling base.OnModelCreating(builder);

            builder.Entity<ReplyModel>()
                .HasOne(r => r.Topic)
                .WithMany(t => t.Replies)
                .HasForeignKey(r => r.TopicId)
                .OnDelete(DeleteBehavior.Cascade);//when an administrator or moderator deletes a Topic, every single comment or reply underneath that topic is instantly deleted from the database automatically.

            builder.Entity<ReplyModel>()
                .HasOne(r => r.ParentReply)
                .WithMany(r => r.Children)
                .HasForeignKey(r => r.ParentReplyId)
                .OnDelete(DeleteBehavior.Restrict); //when an administrator or moderator deletes a Reply, only that specific reply is deleted from the database.

            builder.Entity<ReplyModel>()
                .HasOne(r => r.User)
                .WithMany() // Leaves empty if your User model doesn't track a collection of Replies
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict); //when an administrator or moderator deletes a User, every single comment or reply made by that user will remain in the database but the UserId foreign key will be set to null. This preserves the integrity of the discussion threads while allowing for user moderation. 

            builder.Entity<TopicVoteModel>()
                .HasOne(v => v.Topic)
                .WithMany(t => t.TopicVotes)
                .HasForeignKey(v => v.TopicId)
                .OnDelete(DeleteBehavior.Restrict); // must delete the votes first before the database will allow the topic itself to be destroyed. see var topicVotes = _context.TopicVote.Where(v => v.TopicId == id); _context.TopicVote.RemoveRange(topicVotes);  in DeletedPosts.cshtml.cs for where this is applied.

            builder.Entity<ReplyVoteModel>() 
                .HasOne(v => v.Reply) 
                .WithMany(r => r.ReplyVotes) 
                .HasForeignKey(v => v.ReplyId) 
                .OnDelete(DeleteBehavior.Restrict); //must delete the votes first before the database will allow the reply itself to be destroyed. see var votes = _context.ReplyVote.Where(v => v.ReplyId == replyId); _context.ReplyVote.RemoveRange(votes); in DeletedPosts.cshtml.cs for where this is applied.
        }

    }
}

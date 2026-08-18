using Azure.Core;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using System.Net;
using System.Net.Mail;

namespace SS_Website.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _config;
        public EmailSender(IConfiguration config)
        {
            _config = config;
        }
        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var smtpHost = _config["Email:SmtpHost"] ?? throw new InvalidOperationException("Email:SmtpHost is missing in configuration."); // Get the SMTP host from configuration, throw an exception if it's missing
            var smtpPortString = _config["Email:SmtpPort"] ?? throw new InvalidOperationException("Email:SmtpPort is missing in configuration."); // Get the SMTP port from configuration, throw an exception if it's missing
            if (!int.TryParse(smtpPortString, out var smtpPort))
                throw new InvalidOperationException("Email:SmtpPort must be a valid integer."); // Ensure the SMTP port is a valid integer

            var smtpUser = _config["Email:SmtpUser"] ?? throw new InvalidOperationException("Email:SmtpUser is missing in configuration."); // Get the SMTP user from configuration, throw an exception if it's missing
            var smtpPass = _config["Email:SmtpPass"] ?? throw new InvalidOperationException("Email:SmtpPass is missing in configuration."); // Get the SMTP password from configuration, throw an exception if it's missing
            var fromEmail = _config["Email:From"] ?? throw new InvalidOperationException("Email:From is missing in configuration."); // Get the from email address from configuration, throw an exception if it's missing

            using var client = new SmtpClient(smtpHost, smtpPort)
            {
                Credentials = new NetworkCredential(smtpUser, smtpPass),
                EnableSsl = true // Enable SSL for secure email transmission
            }; // create a new SmtpClient with the specified host and port, and set the credentials and SSL settings

            var mail = new MailMessage(fromEmail, email, subject, htmlMessage)
            {
                IsBodyHtml = true // Set the email body to HTML format
            }; //create a new MailMessage with the specified from and to addresses, subject, and body

            await client.SendMailAsync(mail);

            //return Task.CompletedTask; // Debugging purposes
        }
    }
}

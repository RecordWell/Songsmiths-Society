using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using static SS_Website.Models.ReportModel;

namespace SS_Website.Areas.Identity.Data;
//This one is for the login and registrationn system

// Add profile data for application users by adding properties to the SS_WebsiteUser class
public class SS_WebsiteUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty; 
    public DateTime JoinDate { get; set; }
    public int PostCount { get; set; }
    public int ReplyCount { get; set; }
    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string? Description { get; set; }
    public int Reputation { get; set; }
    public string? ProfileUrl { get; set; }
    [StringLength(50, ErrorMessage = "Member Title cannot exceed over 50 characters.")]
    public string? MemberTitle { get; set; }
    public bool IsBanned { get; set; }
    public string? BanReason { get; set; }
    public DateTime? BanUntil { get; set; }
    public string? IsBannedBy { get; set; }

    public bool IsCurrentlyBanned
    {
        get
        {
            if (IsBanned && BanUntil == null)
                return true;

            if (BanUntil.HasValue && BanUntil > DateTime.Now)
                return true;

            return false;
        }
    }

}


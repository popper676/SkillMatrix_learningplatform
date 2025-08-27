using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.Web.Models;

public class UserProfile
{
    public int Id { get; set; }
    
    [Required]
    public string UserId { get; set; } = string.Empty;
    
    [Required]
    [Display(Name = "Full Name")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;
    
    [Display(Name = "Username")]
    [StringLength(50)]
    public string? Username { get; set; }
    
    [Display(Name = "Bio")]
    [StringLength(500)]
    public string? Bio { get; set; }
    
    [Display(Name = "Profile Picture URL")]
    public string? ProfilePictureUrl { get; set; }
    
    [Display(Name = "Date of Birth")]
    public DateTime? DateOfBirth { get; set; }
    
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }
    
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    
    // Navigation property
    public IdentityUser? User { get; set; }
}

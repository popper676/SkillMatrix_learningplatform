using Microsoft.AspNetCore.Identity;

namespace LearningPlatform.Web.Models;

public class Certificate
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public string CertificateNumber { get; set; } = string.Empty;
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    public string StudentName { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    
    // Navigation properties
    public IdentityUser? User { get; set; }
    public Course? Course { get; set; }
}

using Microsoft.AspNetCore.Identity;

namespace LearningPlatform.Web.Models;

public class Enrollment
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public DateTime EnrolledAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public bool IsCompleted { get; set; }
    public int CompletedModules { get; set; }
    public int TotalModules { get; set; }
    
    // Navigation properties
    public IdentityUser? User { get; set; }
    public Course? Course { get; set; }
}

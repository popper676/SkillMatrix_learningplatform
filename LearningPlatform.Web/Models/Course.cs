using Microsoft.AspNetCore.Identity;

namespace LearningPlatform.Web.Models;

public class Course
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string? InstructorId { get; set; }
    public string? InstructorName { get; set; }
    public decimal? Price { get; set; }
    public bool IsFree { get; set; } = true;
    public string? Category { get; set; }
    public int EstimatedHours { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public IdentityUser? Instructor { get; set; }
    public ICollection<Module> Modules { get; set; } = new List<Module>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Certificate> Certificates { get; set; } = new List<Certificate>();
}



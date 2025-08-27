namespace LearningPlatform.Web.Models;

public class Module
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ContentHtml { get; set; }
    public string? VideoUrl { get; set; }
    public string? ImageUrl { get; set; }
    public string? DocumentUrl { get; set; }
    public int OrderIndex { get; set; }
    public int EstimatedMinutes { get; set; }
    public int CourseId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public Course? Course { get; set; }
    public ICollection<UserModuleProgress> UserProgresses { get; set; } = new List<UserModuleProgress>();
}



using Microsoft.AspNetCore.Identity;

namespace LearningPlatform.Web.Models;

public class UserModuleProgress
{
	public string UserId { get; set; } = string.Empty;
	public int ModuleId { get; set; }

	public bool IsCompleted { get; set; }
	public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

	public IdentityUser? User { get; set; }
	public Module? Module { get; set; }
}



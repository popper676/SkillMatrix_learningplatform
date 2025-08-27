using LearningPlatform.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Controllers;

[Authorize(Roles = "Admin")]
public class FileSecurityController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<FileSecurityController> _logger;

    public FileSecurityController(ApplicationDbContext db, ILogger<FileSecurityController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> MigrateFileUrls()
    {
        try
        {
            var updated = 0;

            // Update course thumbnails
            var coursesWithOldUrls = await _db.Courses
                .Where(c => c.ThumbnailUrl != null && c.ThumbnailUrl.StartsWith("/uploads/"))
                .ToListAsync();

            foreach (var course in coursesWithOldUrls)
            {
                course.ThumbnailUrl = course.ThumbnailUrl!.Replace("/uploads/", "/secure-file/");
                updated++;
            }

            // Update module videos
            var modulesWithOldVideoUrls = await _db.Modules
                .Where(m => m.VideoUrl != null && m.VideoUrl.StartsWith("/uploads/"))
                .ToListAsync();

            foreach (var module in modulesWithOldVideoUrls)
            {
                module.VideoUrl = module.VideoUrl!.Replace("/uploads/", "/secure-file/");
                updated++;
            }

            // Update module images
            var modulesWithOldImageUrls = await _db.Modules
                .Where(m => m.ImageUrl != null && m.ImageUrl.StartsWith("/uploads/"))
                .ToListAsync();

            foreach (var module in modulesWithOldImageUrls)
            {
                module.ImageUrl = module.ImageUrl!.Replace("/uploads/", "/secure-file/");
                updated++;
            }

            // Update module documents
            var modulesWithOldDocUrls = await _db.Modules
                .Where(m => m.DocumentUrl != null && m.DocumentUrl.StartsWith("/uploads/"))
                .ToListAsync();

            foreach (var module in modulesWithOldDocUrls)
            {
                module.DocumentUrl = module.DocumentUrl!.Replace("/uploads/", "/secure-file/");
                updated++;
            }

            // Update user profile pictures
            var profilesWithOldUrls = await _db.UserProfiles
                .Where(p => p.ProfilePictureUrl != null && p.ProfilePictureUrl.StartsWith("/uploads/"))
                .ToListAsync();

            foreach (var profile in profilesWithOldUrls)
            {
                profile.ProfilePictureUrl = profile.ProfilePictureUrl!.Replace("/uploads/", "/secure-file/");
                updated++;
            }

            await _db.SaveChangesAsync();

            _logger.LogInformation("File URL migration completed. Updated {Count} records", updated);
            
            return Json(new { success = true, message = $"Successfully migrated {updated} file URLs to secure format" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "File URL migration failed");
            return Json(new { success = false, message = "Migration failed: " + ex.Message });
        }
    }
}

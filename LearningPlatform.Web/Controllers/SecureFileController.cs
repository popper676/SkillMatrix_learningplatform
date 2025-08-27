using LearningPlatform.Web.Data;
using LearningPlatform.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LearningPlatform.Web.Controllers;

[AllowAnonymous]
public class SecureFileController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<SecureFileController> _logger;

    public SecureFileController(
        ApplicationDbContext db, 
        UserManager<IdentityUser> userManager,
        IWebHostEnvironment environment,
        ILogger<SecureFileController> logger)
    {
        _db = db;
        _userManager = userManager;
        _environment = environment;
        _logger = logger;
    }

    [HttpGet("secure-file/{folder}/{filename}")]
    public async Task<IActionResult> GetFile(string folder, string filename)
    {
        try
        {
            // Validate folder
            if (folder != "images" && folder != "videos" && folder != "documents")
            {
                _logger.LogWarning("Unauthorized file access attempt - invalid folder: {Folder} by user {UserId}", folder, User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return NotFound();
            }

            // Validate filename format (should be our secure format)
            if (string.IsNullOrWhiteSpace(filename) || !IsSecureFilename(filename))
            {
                _logger.LogWarning("Unauthorized file access attempt - invalid filename: {Filename} by user {UserId}", filename, User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return NotFound();
            }

            // Construct secure file path (outside wwwroot)
            var filePath = Path.Combine(_environment.ContentRootPath, "uploads", folder, filename);
            
            // Ensure file exists and is within expected directory
            if (!System.IO.File.Exists(filePath) || !IsPathSecure(filePath, folder))
            {
                _logger.LogWarning("File not found or path traversal attempt: {FilePath} by user {UserId}", filePath, User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return NotFound();
            }

            // Check authorization for this file
            if (!await CanAccessFile(folder, filename))
            {
                _logger.LogWarning("Unauthorized file access denied: {Folder}/{Filename} by user {UserId}", folder, filename, User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return Forbid();
            }

            // Serve the file securely
            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            var contentType = GetContentType(filename);
            
            // Add security headers
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Content-Security-Policy"] = "default-src 'none'";
            
            _logger.LogInformation("Secure file served: {Folder}/{Filename} to user {UserId}", folder, filename, User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            
            return File(fileBytes, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error serving secure file: {Folder}/{Filename}", folder, filename);
            return NotFound();
        }
    }

    private async Task<bool> CanAccessFile(string folder, string filename)
    {
        var userId = User.Identity?.IsAuthenticated == true ? User.FindFirst(ClaimTypes.NameIdentifier)?.Value : null;
        var secureFilePath = $"/secure-file/{folder}/{filename}";

        // Admins can access all files
        if (User.IsInRole("Admin"))
            return true;

        // Images have different access rules
        if (folder == "images")
        {
            // Course thumbnails - PUBLIC ACCESS for browsing
            var courseWithThumbnail = await _db.Courses.FirstOrDefaultAsync(c => c.ThumbnailUrl == secureFilePath);
            if (courseWithThumbnail != null)
            {
                return true; // Anyone can see course thumbnails for browsing
            }

            // Profile pictures - only user themselves (if logged in)
            if (!string.IsNullOrEmpty(userId))
            {
                var userProfile = await _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId && p.ProfilePictureUrl == secureFilePath);
                if (userProfile != null)
                    return true;
            }

            // Module images - require enrollment or ownership
            var moduleWithImage = await _db.Modules.Include(m => m.Course).FirstOrDefaultAsync(m => m.ImageUrl == secureFilePath);
            if (moduleWithImage != null)
            {
                // Teachers can access their own module images
                if (!string.IsNullOrEmpty(userId) && User.IsInRole("Teacher") && moduleWithImage.Course?.InstructorId == userId)
                    return true;

                // Students can access module images if enrolled in the course
                if (!string.IsNullOrEmpty(userId))
                {
                    var isEnrolled = await _db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == moduleWithImage.CourseId);
                    if (isEnrolled)
                        return true;
                }

                // For non-enrolled users, deny access to module images
                return false;
            }
        }

        // Videos and documents - REQUIRE LOGIN and enrollment/ownership
        if (folder == "videos" || folder == "documents")
        {
            // Must be logged in to access videos/documents
            if (string.IsNullOrEmpty(userId))
                return false;

            // Teachers can access their own course content
            if (User.IsInRole("Teacher"))
            {
                var moduleWithMedia = await _db.Modules.Include(m => m.Course)
                    .FirstOrDefaultAsync(m => m.VideoUrl == secureFilePath || m.DocumentUrl == secureFilePath);
                
                if (moduleWithMedia?.Course?.InstructorId == userId)
                    return true;
            }

            // Students can access content only if enrolled in the course
            var module = await _db.Modules.Include(m => m.Course)
                .FirstOrDefaultAsync(m => m.VideoUrl == secureFilePath || m.DocumentUrl == secureFilePath);
                
            if (module != null)
            {
                var isEnrolled = await _db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == module.CourseId);
                return isEnrolled;
            }
        }

        return false;
    }

    private bool IsSecureFilename(string filename)
    {
        // Our secure filenames are 32 hex characters + extension
        var parts = filename.Split('.');
        if (parts.Length != 2) return false;
        
        var namepart = parts[0];
        var extension = "." + parts[1].ToLowerInvariant();
        
        // Check if it's our secure format (32 hex chars)
        return namepart.Length == 32 && namepart.All(c => char.IsDigit(c) || (c >= 'a' && c <= 'f'));
    }

    private bool IsPathSecure(string filePath, string expectedFolder)
    {
        var uploadsPath = Path.Combine(_environment.ContentRootPath, "uploads", expectedFolder);
        var fullUploadsPath = Path.GetFullPath(uploadsPath);
        var fullFilePath = Path.GetFullPath(filePath);
        
        return fullFilePath.StartsWith(fullUploadsPath);
    }

    private static string GetContentType(string filename)
    {
        var extension = Path.GetExtension(filename).ToLowerInvariant();
        
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".mp4" => "video/mp4",
            ".webm" => "video/webm",
            ".ogg" => "video/ogg",
            ".mov" => "video/quicktime",
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".txt" => "text/plain",
            _ => "application/octet-stream"
        };
    }
}

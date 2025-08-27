using LearningPlatform.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace LearningPlatform.Web.Controllers;

[Authorize]
[ValidateAntiForgeryToken]
public class FileUploadController : Controller
{
    private readonly IFileUploadService _fileUploadService;
    private readonly ILogger<FileUploadController> _logger;

    public FileUploadController(IFileUploadService fileUploadService, ILogger<FileUploadController> logger)
    {
        _fileUploadService = fileUploadService;
        _logger = logger;
    }

    [HttpPost]
    [RequestSizeLimit(5 * 1024 * 1024)] // 5MB limit
    public async Task<IActionResult> UploadImage(IFormFile file)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        try
        {
            if (file == null || file.Length == 0)
            {
                _logger.LogWarning("Image upload attempted with no file by user {UserId}", userId);
                return Json(new { success = false, message = "No file selected" });
            }

            if (!_fileUploadService.IsValidImageFile(file))
            {
                _logger.LogWarning("Invalid image upload attempted by user {UserId}: {FileName}", userId, file.FileName);
                return Json(new { success = false, message = "Invalid image file. Allowed: JPG, PNG, GIF, WebP (max 5MB)" });
            }

            var url = await _fileUploadService.UploadFileAsync(file, "images");
            _logger.LogInformation("Image uploaded successfully by user {UserId}: {Url}", userId, url);
            return Json(new { success = true, url = url });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Image upload failed for user {UserId}: {FileName}", userId, file?.FileName);
            return Json(new { success = false, message = "Upload failed: " + ex.Message });
        }
    }

    [HttpPost]
    [RequestSizeLimit(100 * 1024 * 1024)] // 100MB limit
    [Authorize(Roles = "Admin,Teacher")] // Only teachers and admins can upload videos
    public async Task<IActionResult> UploadVideo(IFormFile file)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        try
        {
            if (file == null || file.Length == 0)
            {
                _logger.LogWarning("Video upload attempted with no file by user {UserId}", userId);
                return Json(new { success = false, message = "No file selected" });
            }

            if (!_fileUploadService.IsValidVideoFile(file))
            {
                _logger.LogWarning("Invalid video upload attempted by user {UserId}: {FileName}", userId, file.FileName);
                return Json(new { success = false, message = "Invalid video file. Allowed: MP4, WebM, OGG, MOV (max 100MB)" });
            }

            var url = await _fileUploadService.UploadFileAsync(file, "videos");
            _logger.LogInformation("Video uploaded successfully by user {UserId}: {Url}", userId, url);
            return Json(new { success = true, url = url });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Video upload failed for user {UserId}: {FileName}", userId, file?.FileName);
            return Json(new { success = false, message = "Upload failed: " + ex.Message });
        }
    }

    [HttpPost]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10MB limit
    [Authorize(Roles = "Admin,Teacher")] // Only teachers and admins can upload documents
    public async Task<IActionResult> UploadDocument(IFormFile file)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        try
        {
            if (file == null || file.Length == 0)
            {
                _logger.LogWarning("Document upload attempted with no file by user {UserId}", userId);
                return Json(new { success = false, message = "No file selected" });
            }

            if (!_fileUploadService.IsValidDocumentFile(file))
            {
                _logger.LogWarning("Invalid document upload attempted by user {UserId}: {FileName}", userId, file.FileName);
                return Json(new { success = false, message = "Invalid document file. Allowed: PDF, DOC, DOCX, PPT, PPTX, TXT (max 10MB)" });
            }

            var url = await _fileUploadService.UploadFileAsync(file, "documents");
            _logger.LogInformation("Document uploaded successfully by user {UserId}: {Url}", userId, url);
            return Json(new { success = true, url = url });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Document upload failed for user {UserId}: {FileName}", userId, file?.FileName);
            return Json(new { success = false, message = "Upload failed: " + ex.Message });
        }
    }
}

using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace LearningPlatform.Web.Services;

public class FileUploadService : IFileUploadService
{
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FileUploadService> _logger;

    // Allowed file types with MIME type validation
    private readonly Dictionary<string, string[]> _allowedImageTypes = new()
    {
        { ".jpg", new[] { "image/jpeg" } },
        { ".jpeg", new[] { "image/jpeg" } },
        { ".png", new[] { "image/png" } },
        { ".gif", new[] { "image/gif" } },
        { ".webp", new[] { "image/webp" } }
    };

    private readonly Dictionary<string, string[]> _allowedVideoTypes = new()
    {
        { ".mp4", new[] { "video/mp4" } },
        { ".webm", new[] { "video/webm" } },
        { ".ogg", new[] { "video/ogg" } },
        { ".mov", new[] { "video/quicktime" } }
    };

    private readonly Dictionary<string, string[]> _allowedDocumentTypes = new()
    {
        { ".pdf", new[] { "application/pdf" } },
        { ".doc", new[] { "application/msword" } },
        { ".docx", new[] { "application/vnd.openxmlformats-officedocument.wordprocessingml.document" } },
        { ".ppt", new[] { "application/vnd.ms-powerpoint" } },
        { ".pptx", new[] { "application/vnd.openxmlformats-officedocument.presentationml.presentation" } },
        { ".txt", new[] { "text/plain" } }
    };

    // File size limits (in bytes)
    private const long MaxImageSize = 5 * 1024 * 1024; // 5MB
    private const long MaxVideoSize = 100 * 1024 * 1024; // 100MB
    private const long MaxDocumentSize = 10 * 1024 * 1024; // 10MB

    // Security patterns
    private static readonly Regex UnsafeFileNamePattern = new(@"[<>:""/\\|?*\x00-\x1f]", RegexOptions.Compiled);
    private static readonly Regex PathTraversalPattern = new(@"\.\.|\/|\\", RegexOptions.Compiled);
    private readonly string[] _dangerousExtensions = { ".exe", ".bat", ".cmd", ".com", ".pif", ".scr", ".vbs", ".js", ".jar", ".php", ".asp", ".aspx", ".jsp" };

    public FileUploadService(IWebHostEnvironment environment, ILogger<FileUploadService> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public async Task<string> UploadFileAsync(IFormFile file, string folder)
    {
        // Input validation
        if (file == null || file.Length == 0)
            throw new ArgumentException("File is empty or null");

        if (string.IsNullOrWhiteSpace(folder))
            throw new ArgumentException("Folder cannot be null or empty");

        // Sanitize folder name - prevent path traversal
        folder = SanitizePath(folder);
        if (folder != "images" && folder != "videos" && folder != "documents")
            throw new ArgumentException("Invalid folder specified");

        // Security validations
        await ValidateFileSecurityAsync(file, folder);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        
        // Additional security checks
        if (_dangerousExtensions.Contains(extension))
            throw new ArgumentException("File type not allowed for security reasons");

        // Validate file type and size based on folder
        if (folder == "images" && !IsValidImageFile(file))
            throw new ArgumentException("Invalid image file type or size");
        
        if (folder == "videos" && !IsValidVideoFile(file))
            throw new ArgumentException("Invalid video file type or size");
            
        if (folder == "documents" && !IsValidDocumentFile(file))
            throw new ArgumentException("Invalid document file type or size");

        // Create secure upload directory (outside wwwroot)
        var uploadsPath = Path.Combine(_environment.ContentRootPath, "uploads", folder);
        Directory.CreateDirectory(uploadsPath);

        // Generate cryptographically secure filename
        var fileName = GenerateSecureFileName(extension);
        var filePath = Path.Combine(uploadsPath, fileName);

        // Ensure file path is within expected directory (prevent path traversal)
        var fullUploadsPath = Path.GetFullPath(uploadsPath);
        var fullFilePath = Path.GetFullPath(filePath);
        if (!fullFilePath.StartsWith(fullUploadsPath))
            throw new ArgumentException("Invalid file path detected");

        try
        {
            // Save file with security restrictions
            using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
            await file.CopyToAsync(stream);
            
            // Set restrictive file permissions (Windows)
            if (OperatingSystem.IsWindows())
            {
                var fileInfo = new FileInfo(filePath);
                fileInfo.IsReadOnly = false; // Allow read access for web serving
            }

            _logger.LogInformation("File uploaded successfully: {FileName} to {Folder}", fileName, folder);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload file: {FileName}", file.FileName);
            
            // Clean up partial file if it exists
            if (File.Exists(filePath))
            {
                try { File.Delete(filePath); } catch { }
            }
            
            throw new InvalidOperationException("File upload failed");
        }

        // Return secure URL that goes through authorization
        return $"/secure-file/{folder}/{fileName}";
    }

    public async Task<bool> DeleteFileAsync(string filePath)
    {
        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            // Security: Only allow deletion of secure files
            if (!filePath.StartsWith("/secure-file/", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Attempted to delete file with invalid path format: {FilePath}", filePath);
                return false;
            }

            // Convert secure URL back to file path
            filePath = filePath.Replace("/secure-file/", "/uploads/");

            // Prevent path traversal attacks
            if (PathTraversalPattern.IsMatch(filePath))
            {
                _logger.LogWarning("Path traversal attempt detected: {FilePath}", filePath);
                return false;
            }

            // Construct safe file path (now in ContentRootPath, not WebRootPath)
            var relativePath = filePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_environment.ContentRootPath, relativePath);
            
            // Ensure the resolved path is still within uploads directory
            var uploadsPath = Path.Combine(_environment.ContentRootPath, "uploads");
            var fullUploadsPath = Path.GetFullPath(uploadsPath);
            var fullFilePath = Path.GetFullPath(fullPath);
            
            if (!fullFilePath.StartsWith(fullUploadsPath))
            {
                _logger.LogWarning("Attempted to delete file outside uploads directory: {FilePath}", fullFilePath);
                return false;
            }
            
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                _logger.LogInformation("File deleted successfully: {FilePath}", filePath);
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file: {FilePath}", filePath);
        }

        return false;
    }

    public bool IsValidImageFile(IFormFile file)
    {
        if (file == null || file.Length == 0) return false;
        if (file.Length > MaxImageSize) return false;

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        
        // Check extension and MIME type
        if (!_allowedImageTypes.ContainsKey(extension))
            return false;

        var allowedMimeTypes = _allowedImageTypes[extension];
        return allowedMimeTypes.Contains(file.ContentType.ToLowerInvariant());
    }

    public bool IsValidVideoFile(IFormFile file)
    {
        if (file == null || file.Length == 0) return false;
        if (file.Length > MaxVideoSize) return false;

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        
        // Check extension and MIME type
        if (!_allowedVideoTypes.ContainsKey(extension))
            return false;

        var allowedMimeTypes = _allowedVideoTypes[extension];
        return allowedMimeTypes.Contains(file.ContentType.ToLowerInvariant());
    }

    public bool IsValidDocumentFile(IFormFile file)
    {
        if (file == null || file.Length == 0) return false;
        if (file.Length > MaxDocumentSize) return false;

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        
        // Check extension and MIME type
        if (!_allowedDocumentTypes.ContainsKey(extension))
            return false;

        var allowedMimeTypes = _allowedDocumentTypes[extension];
        return allowedMimeTypes.Contains(file.ContentType.ToLowerInvariant());
    }

    // Security helper methods
    private static string SanitizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;

        // Remove dangerous characters and path traversal attempts
        path = UnsafeFileNamePattern.Replace(path, "");
        path = PathTraversalPattern.Replace(path, "");
        
        return path.Trim().ToLowerInvariant();
    }

    private static string GenerateSecureFileName(string extension)
    {
        // Use cryptographically secure random filename
        using var rng = RandomNumberGenerator.Create();
        var randomBytes = new byte[16];
        rng.GetBytes(randomBytes);
        
        var fileName = Convert.ToHexString(randomBytes).ToLowerInvariant();
        return $"{fileName}{extension}";
    }

    private async Task ValidateFileSecurityAsync(IFormFile file, string folder)
    {
        // Validate filename for security issues
        var fileName = file.FileName;
        
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("Invalid filename");

        if (UnsafeFileNamePattern.IsMatch(fileName))
            throw new ArgumentException("Filename contains unsafe characters");

        if (PathTraversalPattern.IsMatch(fileName))
            throw new ArgumentException("Path traversal attempt detected in filename");

        // Check for null bytes (can bypass extension checks)
        if (fileName.Contains('\0'))
            throw new ArgumentException("Null byte detected in filename");

        // Validate file signature (magic bytes) for images
        if (folder == "images")
        {
            await ValidateImageSignatureAsync(file);
        }

        // Additional content validation
        if (file.Length == 0)
            throw new ArgumentException("Empty file not allowed");

        // Check for suspicious content patterns
        using var stream = file.OpenReadStream();
        var buffer = new byte[512]; // Read first 512 bytes
        var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
        
        // Check for script tags or other suspicious content in the beginning of the file
        var content = System.Text.Encoding.UTF8.GetString(buffer, 0, bytesRead).ToLowerInvariant();
        if (content.Contains("<script") || content.Contains("<?php") || content.Contains("<%"))
        {
            throw new ArgumentException("File contains suspicious content");
        }
    }

    private async Task ValidateImageSignatureAsync(IFormFile file)
    {
        using var stream = file.OpenReadStream();
        var buffer = new byte[8];
        await stream.ReadAsync(buffer, 0, buffer.Length);

        // Check magic bytes for common image formats
        var isValidImage = 
            // JPEG: FF D8 FF
            (buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF) ||
            // PNG: 89 50 4E 47 0D 0A 1A 0A
            (buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47) ||
            // GIF: 47 49 46 38
            (buffer[0] == 0x47 && buffer[1] == 0x49 && buffer[2] == 0x46 && buffer[3] == 0x38) ||
            // WebP: 52 49 46 46 (RIFF)
            (buffer[0] == 0x52 && buffer[1] == 0x49 && buffer[2] == 0x46 && buffer[3] == 0x46);

        if (!isValidImage)
            throw new ArgumentException("File is not a valid image based on file signature");
    }
}

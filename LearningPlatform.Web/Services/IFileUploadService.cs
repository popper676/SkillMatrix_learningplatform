namespace LearningPlatform.Web.Services;

public interface IFileUploadService
{
    Task<string> UploadFileAsync(IFormFile file, string folder);
    Task<bool> DeleteFileAsync(string filePath);
    bool IsValidImageFile(IFormFile file);
    bool IsValidVideoFile(IFormFile file);
    bool IsValidDocumentFile(IFormFile file);
}

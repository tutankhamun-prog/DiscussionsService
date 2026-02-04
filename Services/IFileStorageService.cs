namespace DiscussionsService.Services
{
    public interface IFileStorageService
    {
        Task<string> SaveFileAsync(IFormFile file, string chatId);
        Task<bool> DeleteFileAsync(string fileUrl);
        string GetFileUrl(string fileName);
    }
}
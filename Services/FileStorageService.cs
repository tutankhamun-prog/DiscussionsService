namespace DiscussionsService.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FileStorageService> _logger;
        private readonly string _uploadsFolder;

        public FileStorageService(IWebHostEnvironment environment, ILogger<FileStorageService> logger)
        {
            _environment = environment;
            _logger = logger;

            // Créer le dossier uploads dans wwwroot
            _uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");

            if (!Directory.Exists(_uploadsFolder))
            {
                Directory.CreateDirectory(_uploadsFolder);
                _logger.LogInformation("Created uploads folder at: {Path}", _uploadsFolder);
            }
        }

        public async Task<string> SaveFileAsync(IFormFile file, string chatId)
        {
            try
            {
                // Validation
                if (file == null || file.Length == 0)
                {
                    throw new ArgumentException("File is empty or null");
                }

                // Limiter la taille (50 MB max)
                const long maxFileSize = 50 * 1024 * 1024;
                if (file.Length > maxFileSize)
                {
                    throw new ArgumentException($"File size exceeds maximum allowed size of {maxFileSize / 1024 / 1024} MB");
                }

                // Créer un nom de fichier unique
                var fileExtension = Path.GetExtension(file.FileName);
                var uniqueFileName = $"{chatId}_{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(_uploadsFolder, uniqueFileName);

                // Sauvegarder le fichier
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                _logger.LogInformation("File saved successfully: {FileName}", uniqueFileName);

                return uniqueFileName;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving file: {FileName}", file.FileName);
                throw;
            }
        }

        public async Task<bool> DeleteFileAsync(string fileUrl)
        {
            try
            {
                // Extraire le nom du fichier de l'URL
                var fileName = Path.GetFileName(fileUrl);
                var filePath = Path.Combine(_uploadsFolder, fileName);

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    _logger.LogInformation("File deleted successfully: {FileName}", fileName);
                    return true;
                }

                _logger.LogWarning("File not found for deletion: {FileName}", fileName);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file: {FileUrl}", fileUrl);
                return false;
            }
        }

        public string GetFileUrl(string fileName)
        {
            // Retourner l'URL relative
            return $"/uploads/{fileName}";
        }
    }
}
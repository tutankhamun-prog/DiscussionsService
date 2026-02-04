using Microsoft.AspNetCore.Mvc;
using DiscussionsService.Services;

namespace DiscussionsService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FilesController : ControllerBase
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<FilesController> _logger;

        public FilesController(IFileStorageService fileStorageService, ILogger<FilesController> logger)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadFile([FromForm] FileUploadRequest request)
        {
            try
            {
                if (request.File == null || request.File.Length == 0)
                {
                    return BadRequest(new { message = "No file uploaded" });
                }

                if (string.IsNullOrEmpty(request.ChatId))
                {
                    return BadRequest(new { message = "Chat ID is required" });
                }

                _logger.LogInformation("Uploading file: {FileName}, Size: {Size} bytes, ChatId: {ChatId}",
                    request.File.FileName, request.File.Length, request.ChatId);

                // Sauvegarder le fichier
                var fileName = await _fileStorageService.SaveFileAsync(request.File, request.ChatId);
                var fileUrl = _fileStorageService.GetFileUrl(fileName);

                // Retourner les informations du fichier
                return Ok(new
                {
                    fileName = request.File.FileName,
                    fileUrl = fileUrl,
                    fileSize = request.File.Length,
                    contentType = request.File.ContentType
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid file upload request");
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file");
                return StatusCode(500, new { message = "Error uploading file" });
            }
        }

        [HttpDelete("{fileName}")]
        public async Task<IActionResult> DeleteFile(string fileName)
        {
            try
            {
                var deleted = await _fileStorageService.DeleteFileAsync(fileName);

                if (deleted)
                {
                    return Ok(new { message = "File deleted successfully" });
                }

                return NotFound(new { message = "File not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file: {FileName}", fileName);
                return StatusCode(500, new { message = "Error deleting file" });
            }
        }
    }

    // Modèle pour la requête d'upload
    public class FileUploadRequest
    {
        public IFormFile File { get; set; } = null!;
        public string ChatId { get; set; } = string.Empty;
    }
}
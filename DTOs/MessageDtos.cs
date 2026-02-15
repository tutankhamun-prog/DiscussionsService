namespace DiscussionsService.DTOs
{
    // Request pour envoyer un message
    public class SendMessageRequestDto
    {
        public Guid SenderId { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? FileName { get; set; }
        public string? FileUrl { get; set; }
        public long? FileSize { get; set; }
    }

    // Response d'un message
    public class MessageResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string ChatId { get; set; } = string.Empty;
        public string SenderId { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? FileName { get; set; }
        public string? FileUrl { get; set; }
        public long? FileSize { get; set; }
        public string SentAt { get; set; } = string.Empty;
        public bool IsEdited { get; set; }
        public string? EditedAt { get; set; }
        public bool IsSystemMessage { get; set; } = false;
    }
}
namespace DiscussionService.Events
{
    public class MessageSentEvent
    {
        public string MessageId { get; set; } = string.Empty;
        public string ChatId { get; set; } = string.Empty;
        public string SenderId { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public string? FileName { get; set; }
        public string? FileUrl { get; set; }
    }
}
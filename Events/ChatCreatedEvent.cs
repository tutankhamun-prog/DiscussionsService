namespace DiscussionService.Events
{
    public class ChatCreatedEvent
    {
        public string ChatId { get; set; } = string.Empty;
        public string Titre { get; set; } = string.Empty;
        public string ChatType { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
namespace DiscussionsService.DTOs
{
    // Request pour créer un chat
    public class CreateChatRequestDto
    {
        public string Titre { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string ChatType { get; set; } = "Private"; // Private, Team, General
        public Guid? EnvironmentId { get; set; }
        public Guid? TeamId { get; set; }
        public List<Guid> ParticipantIds { get; set; } = new List<Guid>();
    }

    // Request pour mettre à jour un chat
    public class UpdateChatRequestDto
    {
        public string Titre { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    // Response d'un chat
    public class ChatResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string Titre { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string ChatType { get; set; } = string.Empty;
        public Guid? EnvironmentId { get; set; }
        public Guid? TeamId { get; set; }
        public string DateCreation { get; set; } = string.Empty;
        public List<ParticipantDto> Participants { get; set; } = new List<ParticipantDto>();
        public int MessageCount { get; set; }
        public int UnreadCount { get; set; } = 0;  
        public string? LastMessageAt { get; set; }  
        public string? LastMessagePreview { get; set; }  
    }

    // Participant dans un chat
    public class ParticipantDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string JoinedAt { get; set; } = string.Empty;
    }
}
using DiscussionsService.DTOs;

namespace DiscussionsService.Services
{
    public interface IChatService
    {
        Task<ChatResponseDto?> GetChatByIdAsync(Guid id);
        Task<IEnumerable<ChatResponseDto>> GetAllChatsAsync();
        Task<IEnumerable<ChatResponseDto>> GetChatsByUserIdAsync(Guid userId);
        Task<ChatResponseDto> CreateChatAsync(CreateChatRequestDto request);
        Task<ChatResponseDto> UpdateChatAsync(Guid id, UpdateChatRequestDto request);
        Task<bool> DeleteChatAsync(Guid id);
        Task<IEnumerable<MessageResponseDto>> GetChatMessagesAsync(Guid chatId);
        Task<MessageResponseDto> SendMessageAsync(Guid chatId, SendMessageRequestDto request);
        Task MarkChatAsReadAsync(Guid chatId, Guid userId);
        Task<int> GetUnreadCountAsync(Guid chatId, Guid userId);
    }
}
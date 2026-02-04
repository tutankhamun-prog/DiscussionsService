using DiscussionsService.Models;

namespace DiscussionsService.Repositories
{
    public interface IMessageRepository
    {
        Task<Message?> GetByIdAsync(Guid id);
        Task<IEnumerable<Message>> GetByChatIdAsync(Guid chatId);
        Task<Message> CreateAsync(Message message);
        Task<Message> UpdateAsync(Message message);
        Task<bool> DeleteAsync(Guid id);
    }
}
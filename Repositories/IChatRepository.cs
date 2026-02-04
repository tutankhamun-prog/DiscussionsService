using DiscussionsService.Models;

namespace DiscussionsService.Repositories
{
    public interface IChatRepository
    {
        Task<Chat?> GetByIdAsync(Guid id);
        Task<IEnumerable<Chat>> GetAllAsync();
        Task<IEnumerable<Chat>> GetByEnvironmentIdAsync(Guid environmentId);
        Task<IEnumerable<Chat>> GetByTeamIdAsync(Guid teamId);
        Task<IEnumerable<Chat>> GetByUserIdAsync(Guid userId);
        Task<Chat> CreateAsync(Chat chat);
        Task<Chat> UpdateAsync(Chat chat);
        Task<bool> DeleteAsync(Guid id);
        Task<bool> ExistsAsync(Guid id);
    }
}
using Microsoft.EntityFrameworkCore;
using DiscussionsService.Data;
using DiscussionsService.Models;

namespace DiscussionsService.Repositories
{
    public class ChatRepository : IChatRepository
    {
        private readonly ApplicationDbContext _context;

        public ChatRepository(ApplicationDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<Chat?> GetByIdAsync(Guid id)
        {
            return await _context.Chats
                .Include(c => c.Participants)
                .Include(c => c.Messages)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<IEnumerable<Chat>> GetAllAsync()
        {
            return await _context.Chats
                .Include(c => c.Participants)
                .AsNoTracking()
                .Where(c => c.IsActive)
                .ToListAsync();
        }

        public async Task<IEnumerable<Chat>> GetByEnvironmentIdAsync(Guid environmentId)
        {
            return await _context.Chats
                .Include(c => c.Participants)
                .AsNoTracking()
                .Where(c => c.EnvironmentId == environmentId && c.IsActive)
                .ToListAsync();
        }

        public async Task<IEnumerable<Chat>> GetByTeamIdAsync(Guid teamId)
        {
            return await _context.Chats
                .Include(c => c.Participants)
                .AsNoTracking()
                .Where(c => c.TeamId == teamId && c.IsActive)
                .ToListAsync();
        }

        public async Task<IEnumerable<Chat>> GetByUserIdAsync(Guid userId)
        {
            return await _context.Chats
                .Include(c => c.Participants)
                .AsNoTracking()
                .Where(c => c.Participants.Any(p => p.UserId == userId) && c.IsActive)
                .ToListAsync();
        }

        public async Task<Chat> CreateAsync(Chat chat)
        {
            if (chat == null)
                throw new ArgumentNullException(nameof(chat));

            await _context.Chats.AddAsync(chat);
            await _context.SaveChangesAsync();
            return chat;
        }

        public async Task<Chat> UpdateAsync(Chat chat)
        {
            if (chat == null)
                throw new ArgumentNullException(nameof(chat));

            _context.Entry(chat).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return chat;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var chat = await _context.Chats.FindAsync(id);
            if (chat == null)
                return false;

            chat.IsActive = false; // Soft delete
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ExistsAsync(Guid id)
        {
            return await _context.Chats.AnyAsync(c => c.Id == id && c.IsActive);
        }
    }
}
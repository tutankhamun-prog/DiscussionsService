using DiscussionService.Events;
using DiscussionService.Services;
using DiscussionsService.Data;
using DiscussionsService.DTOs;
using DiscussionsService.Models;
using DiscussionsService.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace DiscussionsService.Services
{
    public class ChatService : IChatService
    {
        private readonly IChatRepository _chatRepository;
        private readonly IMessageRepository _messageRepository;
        private readonly ILogger<ChatService> _logger;
        private readonly IEventProducer _eventProducer;
        private readonly ApplicationDbContext _dbContext;

        public ChatService(
            IChatRepository chatRepository,
            IMessageRepository messageRepository,
            ILogger<ChatService> logger,
            IEventProducer eventProducer,
            ApplicationDbContext dbContext)
        {
            _chatRepository = chatRepository ?? throw new ArgumentNullException(nameof(chatRepository));
            _messageRepository = messageRepository ?? throw new ArgumentNullException(nameof(messageRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _eventProducer = eventProducer ?? throw new ArgumentNullException(nameof(eventProducer));
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public async Task<ChatResponseDto?> GetChatByIdAsync(Guid id)
        {
            _logger.LogInformation("Getting chat by ID: {ChatId}", id);

            var chat = await _chatRepository.GetByIdAsync(id);
            if (chat == null)
                return null;

            return MapToChatResponseDto(chat);
        }

        public async Task<IEnumerable<ChatResponseDto>> GetAllChatsAsync()
        {
            _logger.LogInformation("Getting all chats");

            var chats = await _chatRepository.GetAllAsync();
            return chats.Select(MapToChatResponseDto);
        }

        public async Task<IEnumerable<ChatResponseDto>> GetChatsByUserIdAsync(Guid userId)
        {
            _logger.LogInformation("Getting chats for user: {UserId}", userId);

            var chats = await _chatRepository.GetByUserIdAsync(userId);
            var chatDtos = new List<ChatResponseDto>();

            foreach (var chat in chats)
            {
                var dto = MapToChatResponseDto(chat);
                dto.UnreadCount = await GetUnreadCountAsync(chat.Id, userId);

                var lastMessage = chat.Messages?.OrderByDescending(m => m.SentAt).FirstOrDefault();
                if (lastMessage != null)
                {
                    dto.LastMessageAt = lastMessage.SentAt.ToString("o");
                    dto.LastMessagePreview = lastMessage.Content?.Length > 50
                        ? lastMessage.Content.Substring(0, 50) + "..."
                        : lastMessage.Content;
                }

                chatDtos.Add(dto);
            }

            return chatDtos;
        }

        public async Task<ChatResponseDto> CreateChatAsync(CreateChatRequestDto request)
        {
            _logger.LogInformation("Creating chat: {ChatTitle}", request.Titre);

            var chat = new Chat
            {
                Titre = request.Titre,
                Description = request.Description,
                ChatType = request.ChatType,
                EnvironmentId = request.EnvironmentId,
                TeamId = request.TeamId,
                DateCreation = DateTime.UtcNow,
                IsActive = true
            };

            // Ajouter les participants
            foreach (var userId in request.ParticipantIds)
            {
                chat.Participants.Add(new ChatParticipant
                {
                    UserId = userId,
                    JoinedAt = DateTime.UtcNow
                });
            }

            var createdChat = await _chatRepository.CreateAsync(chat);

            _logger.LogInformation("Chat created successfully: {ChatId}", createdChat.Id);

            // Publier événement Kafka
            try
            {
                var chatCreatedEvent = new ChatCreatedEvent
                {
                    ChatId = createdChat.Id.ToString(),
                    Titre = createdChat.Titre,
                    ChatType = createdChat.ChatType,
                    CreatedAt = createdChat.DateCreation
                };

                await _eventProducer.ProduceAsync("chat.created", chatCreatedEvent);
                _logger.LogInformation("Chat created event published for: {ChatId}", createdChat.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish chat created event for: {ChatId}", createdChat.Id);
            }

            return MapToChatResponseDto(createdChat);
        }

        public async Task<ChatResponseDto> UpdateChatAsync(Guid id, UpdateChatRequestDto request)
        {
            _logger.LogInformation("Updating chat: {ChatId}", id);

            var chat = await _chatRepository.GetByIdAsync(id);
            if (chat == null)
                throw new KeyNotFoundException($"Chat with ID {id} not found");

            chat.Titre = request.Titre;
            chat.Description = request.Description;

            var updatedChat = await _chatRepository.UpdateAsync(chat);

            _logger.LogInformation("Chat updated successfully: {ChatId}", updatedChat.Id);

            return MapToChatResponseDto(updatedChat);
        }

        public async Task<bool> DeleteChatAsync(Guid id)
        {
            _logger.LogInformation("Deleting chat: {ChatId}", id);

            var result = await _chatRepository.DeleteAsync(id);

            if (result)
                _logger.LogInformation("Chat deleted successfully: {ChatId}", id);

            return result;
        }

        public async Task<IEnumerable<MessageResponseDto>> GetChatMessagesAsync(Guid chatId)
        {
            _logger.LogInformation("Getting messages for chat: {ChatId}", chatId);

            var messages = await _messageRepository.GetByChatIdAsync(chatId);
            return messages.Select(MapToMessageResponseDto);
        }

        public async Task<MessageResponseDto> SendMessageAsync(Guid chatId, SendMessageRequestDto request)
        {
            _logger.LogInformation("Sending message to chat: {ChatId}", chatId);

            var message = new Message
            {
                ChatId = chatId,
                SenderId = request.SenderId,
                Content = request.Content,
                FileName = request.FileName,
                FileUrl = request.FileUrl,
                FileSize = request.FileSize,
                SentAt = DateTime.UtcNow
            };

            var createdMessage = await _messageRepository.CreateAsync(message);

            _logger.LogInformation("Message sent successfully: {MessageId}", createdMessage.Id);

            // Publier événement Kafka
            try
            {
                var messageSentEvent = new MessageSentEvent
                {
                    MessageId = createdMessage.Id.ToString(),
                    ChatId = createdMessage.ChatId.ToString(),
                    SenderId = createdMessage.SenderId.ToString(),
                    Content = createdMessage.Content,
                    SentAt = createdMessage.SentAt,
                    FileName = createdMessage.FileName,
                    FileUrl = createdMessage.FileUrl
                };

                await _eventProducer.ProduceAsync("message.sent", messageSentEvent);
                _logger.LogInformation("Message sent event published for: {MessageId}", createdMessage.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish message sent event for: {MessageId}", createdMessage.Id);
            }

            return MapToMessageResponseDto(createdMessage);
        }

        public async Task MarkChatAsReadAsync(Guid chatId, Guid userId)
        {
            _logger.LogInformation("Marking chat {ChatId} as read for user {UserId}", chatId, userId);

            try
            {
                var lastRead = await _dbContext.LastReadMessages
                    .FirstOrDefaultAsync(l => l.ChatId == chatId && l.UserId == userId);

                if (lastRead == null)
                {
                    lastRead = new LastReadMessage
                    {
                        ChatId = chatId,
                        UserId = userId,
                        LastReadAt = DateTime.UtcNow
                    };
                    await _dbContext.LastReadMessages.AddAsync(lastRead);
                }
                else
                {
                    lastRead.LastReadAt = DateTime.UtcNow;
                }

                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number == 2601)
            {
                _logger.LogWarning("Duplicate key when marking chat as read, updating existing record");
                var lastRead = await _dbContext.LastReadMessages
                    .FirstOrDefaultAsync(l => l.ChatId == chatId && l.UserId == userId);

                if (lastRead != null)
                {
                    lastRead.LastReadAt = DateTime.UtcNow;
                    await _dbContext.SaveChangesAsync();
                }
            }
        }

        public async Task<int> GetUnreadCountAsync(Guid chatId, Guid userId)
        {
            var lastRead = await _dbContext.LastReadMessages
                .FirstOrDefaultAsync(l => l.ChatId == chatId && l.UserId == userId);

            var lastReadTime = lastRead?.LastReadAt ?? DateTime.MinValue;

            var unreadCount = await _dbContext.Messages
                .Where(m => m.ChatId == chatId && m.SentAt > lastReadTime && m.SenderId != userId)
                .CountAsync();

            return unreadCount;
        }

        // Mapping manuel
        private ChatResponseDto MapToChatResponseDto(Chat chat)
        {
            return new ChatResponseDto
            {
                Id = chat.Id.ToString(),
                Titre = chat.Titre,
                Description = chat.Description,
                ChatType = chat.ChatType,
                EnvironmentId = chat.EnvironmentId,
                TeamId = chat.TeamId,
                DateCreation = chat.DateCreation.ToString("o"),
                Participants = chat.Participants.Select(p => new ParticipantDto
                {
                    Id = p.Id.ToString(),
                    UserId = p.UserId.ToString(),
                    JoinedAt = p.JoinedAt.ToString("o")
                }).ToList(),
                MessageCount = chat.Messages?.Count ?? 0
            };
        }

        private MessageResponseDto MapToMessageResponseDto(Message message)
        {
            return new MessageResponseDto
            {
                Id = message.Id.ToString(),
                ChatId = message.ChatId.ToString(),
                SenderId = message.SenderId.ToString(),
                Content = message.Content,
                FileName = message.FileName,
                FileUrl = message.FileUrl,
                FileSize = message.FileSize,
                SentAt = message.SentAt.ToString("o"),
                IsEdited = message.IsEdited,
                EditedAt = message.EditedAt?.ToString("o"),
                IsSystemMessage = message.IsSystemMessage
            };
        }
    }
}
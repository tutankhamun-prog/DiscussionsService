using Microsoft.AspNetCore.SignalR;
using DiscussionsService.DTOs;
using DiscussionsService.Services;

namespace DiscussionsService.Hubs
{
    public class ChatHub : Hub
    {
        private readonly IChatService _chatService;
        private readonly ILogger<ChatHub> _logger;

        public ChatHub(IChatService chatService, ILogger<ChatHub> logger)
        {
            _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // Rejoindre un chat spécifique
        public async Task JoinChat(string chatId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, chatId);
            _logger.LogInformation("User {ConnectionId} joined chat {ChatId}", Context.ConnectionId, chatId);

            // Notifier les autres membres du chat
            await Clients.OthersInGroup(chatId).SendAsync("UserJoined", new
            {
                ConnectionId = Context.ConnectionId,
                JoinedAt = DateTime.UtcNow
            });
        }

        // Quitter un chat
        public async Task LeaveChat(string chatId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, chatId);
            _logger.LogInformation("User {ConnectionId} left chat {ChatId}", Context.ConnectionId, chatId);

            // Notifier les autres membres
            await Clients.OthersInGroup(chatId).SendAsync("UserLeft", new
            {
                ConnectionId = Context.ConnectionId,
                LeftAt = DateTime.UtcNow
            });
        }

        // Envoyer un message dans un chat
        public async Task SendMessage(string chatId, SendMessageRequestDto message)
        {
            try
            {
                _logger.LogInformation("Sending message to chat {ChatId} from user {SenderId}", chatId, message.SenderId);

                // Sauvegarder le message dans la base de données
                var savedMessage = await _chatService.SendMessageAsync(Guid.Parse(chatId), message);

                // Envoyer le message à tous les membres du chat via SignalR
                await Clients.Group(chatId).SendAsync("ReceiveMessage", savedMessage);

                _logger.LogInformation("Message {MessageId} sent successfully to chat {ChatId}", savedMessage.Id, chatId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message to chat {ChatId}", chatId);
                await Clients.Caller.SendAsync("Error", new { message = "Failed to send message" });
            }
        }

        // ✅ Notification de "typing" (l'utilisateur est en train de taper) - CORRIGÉ
        public async Task UserTyping(string chatId, string userId)
        {
            await Clients.OthersInGroup(chatId).SendAsync("UserTyping", chatId, userId);
        }

        // ✅ Notification de "stopped typing" - CORRIGÉ
        public async Task UserStoppedTyping(string chatId, string userId)
        {
            await Clients.OthersInGroup(chatId).SendAsync("UserStoppedTyping", chatId, userId);
        }

        // Gestion de la connexion
        public override async Task OnConnectedAsync()
        {
            _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
            await base.OnConnectedAsync();
        }

        // Gestion de la déconnexion
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
            await base.OnDisconnectedAsync(exception);
        }
    }
}
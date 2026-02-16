using Microsoft.AspNetCore.Mvc;
using DiscussionsService.DTOs;
using DiscussionsService.Services;

namespace DiscussionsService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ChatsController : ControllerBase
    {
        private readonly IChatService _chatService;
        private readonly ILogger<ChatsController> _logger;

        public ChatsController(IChatService chatService, ILogger<ChatsController> logger)
        {
            _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // GET /api/chats
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<ChatResponseDto>), 200)]
        public async Task<ActionResult<IEnumerable<ChatResponseDto>>> GetAllChats()
        {
            var chats = await _chatService.GetAllChatsAsync();
            return Ok(chats);
        }

        // GET /api/chats/{id}
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ChatResponseDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<ChatResponseDto>> GetChatById(Guid id)
        {
            var chat = await _chatService.GetChatByIdAsync(id);
            if (chat == null)
                return NotFound(new { message = $"Chat with ID {id} not found" });

            return Ok(chat);
        }

        // GET /api/chats/user/{userId}
        [HttpGet("user/{userId}")]
        [ProducesResponseType(typeof(IEnumerable<ChatResponseDto>), 200)]
        public async Task<ActionResult<IEnumerable<ChatResponseDto>>> GetChatsByUserId(Guid userId)
        {
            var chats = await _chatService.GetChatsByUserIdAsync(userId);
            return Ok(chats);
        }

        // POST /api/chats
        [HttpPost]
        [ProducesResponseType(typeof(ChatResponseDto), 201)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<ChatResponseDto>> CreateChat([FromBody] CreateChatRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var chat = await _chatService.CreateChatAsync(request);
                return CreatedAtAction(nameof(GetChatById), new { id = chat.Id }, chat);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating chat");
                return StatusCode(500, new { message = "An error occurred while creating the chat" });
            }
        }

        // PUT /api/chats/{id}
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(ChatResponseDto), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<ChatResponseDto>> UpdateChat(Guid id, [FromBody] UpdateChatRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var chat = await _chatService.UpdateChatAsync(id, request);
                return Ok(chat);
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = $"Chat with ID {id} not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating chat {ChatId}", id);
                return StatusCode(500, new { message = "An error occurred while updating the chat" });
            }
        }

        // DELETE /api/chats/{id}
        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> DeleteChat(Guid id)
        {
            try
            {
                var result = await _chatService.DeleteChatAsync(id);
                if (!result)
                    return NotFound(new { message = $"Chat with ID {id} not found" });

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting chat {ChatId}", id);
                return StatusCode(500, new { message = "An error occurred while deleting the chat" });
            }
        }

        // GET /api/chats/{chatId}/messages
        [HttpGet("{chatId}/messages")]
        [ProducesResponseType(typeof(IEnumerable<MessageResponseDto>), 200)]
        public async Task<ActionResult<IEnumerable<MessageResponseDto>>> GetChatMessages(Guid chatId)
        {
            var messages = await _chatService.GetChatMessagesAsync(chatId);
            return Ok(messages);
        }

        // POST /api/chats/{chatId}/messages
        [HttpPost("{chatId}/messages")]
        [ProducesResponseType(typeof(MessageResponseDto), 201)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<MessageResponseDto>> SendMessage(Guid chatId, [FromBody] SendMessageRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var message = await _chatService.SendMessageAsync(chatId, request);
                return CreatedAtAction(nameof(GetChatMessages), new { chatId }, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message to chat {ChatId}", chatId);
                return StatusCode(500, new { message = "An error occurred while sending the message" });
            }
        }

        // POST /api/chats/{chatId}/read
        [HttpPost("{chatId}/read")]
        [ProducesResponseType(200)]
        public async Task<IActionResult> MarkChatAsRead(Guid chatId, [FromBody] MarkAsReadRequestDto request)
        {
            try
            {
                await _chatService.MarkChatAsReadAsync(chatId, request.UserId);
                return Ok(new { message = "Chat marked as read" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking chat {ChatId} as read", chatId);
                return StatusCode(500, new { message = "An error occurred" });
            }
        }

        // GET /api/chats/{chatId}/unread/{userId}
        [HttpGet("{chatId}/unread/{userId}")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> GetUnreadCount(Guid chatId, Guid userId)
        {
            try
            {
                var count = await _chatService.GetUnreadCountAsync(chatId, userId);
                return Ok(count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unread count for chat {ChatId}", chatId);
                return StatusCode(500, new { message = "An error occurred" });
            }
        }
    }

    public class MarkAsReadRequestDto
    {
        public Guid UserId { get; set; }
    }
}
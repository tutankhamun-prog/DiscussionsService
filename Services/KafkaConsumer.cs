using Confluent.Kafka;
using DiscussionsService.Data;
using DiscussionsService.DTOs;
using DiscussionsService.Models;
using DiscussionsService.Repositories;
using DiscussionsService.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Net.Http;
using System.Net.Http.Json;
using ChatMessage = DiscussionsService.Models.Message;

namespace DiscussionsService.Services
{
    public class KafkaConsumer : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;
        private readonly ILogger<KafkaConsumer> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private IConsumer<Ignore, string>? _consumer;

        public KafkaConsumer(
            IServiceProvider serviceProvider,
            IConfiguration configuration,
            ILogger<KafkaConsumer> logger,
            IHttpClientFactory httpClientFactory)
        {
            _serviceProvider = serviceProvider;
            _configuration = configuration;
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var config = new ConsumerConfig
            {
                BootstrapServers = _configuration["Kafka:BootstrapServers"],
                GroupId = _configuration["Kafka:GroupId"],
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = true
            };

            _consumer = new ConsumerBuilder<Ignore, string>(config).Build();
            _consumer.Subscribe(new[] { "environment.created", "environment.user-added", "environment.user-removed" });

            _logger.LogInformation("Kafka Consumer started. Listening to topics: environment.created, environment.user-added, environment.user-removed");

            _ = Task.Run(async () =>
            {
                try
                {
                    while (!stoppingToken.IsCancellationRequested)
                    {
                        try
                        {
                            var consumeResult = _consumer.Consume(TimeSpan.FromMilliseconds(100));

                            if (consumeResult?.Message?.Value != null)
                            {
                                var topic = consumeResult.Topic;
                                _logger.LogInformation("Received message from topic '{Topic}': {Message}", topic, consumeResult.Message.Value);

                                if (topic == "environment.created")
                                {
                                    await HandleEnvironmentCreatedAsync(consumeResult.Message.Value);
                                }
                                else if (topic == "environment.user-added")
                                {
                                    await HandleEnvironmentUserAddedAsync(consumeResult.Message.Value);
                                }
                                else if (topic == "environment.user-removed")
                                {
                                    await HandleEnvironmentUserRemovedAsync(consumeResult.Message.Value);
                                }
                            }
                        }
                        catch (ConsumeException ex)
                        {
                            _logger.LogError(ex, "Error consuming message from Kafka");
                        }

                        await Task.Delay(10, stoppingToken);
                    }
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Kafka Consumer stopped");
                }
                finally
                {
                    _consumer.Close();
                }
            }, stoppingToken);

            await Task.CompletedTask;
        }

        private async Task<string> GetUserDisplayNameAsync(Guid userId)
        {
            try
            {
                var httpClient = _httpClientFactory.CreateClient("UserService");
                var user = await httpClient.GetFromJsonAsync<UserDto>($"/api/Users/{userId}");

                if (user != null)
                {
                    return $"{user.FirstName} {user.LastName}".Trim();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch user {UserId} from UserService", userId);
            }

            return userId.ToString().Substring(0, 8);
        }

        private async Task HandleEnvironmentCreatedAsync(string message)
        {
            try
            {
                _logger.LogInformation("Raw message received: {Message}", message);

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var environmentEvent = JsonSerializer.Deserialize<EnvironmentCreatedEvent>(message, options);

                if (environmentEvent == null)
                {
                    _logger.LogWarning("Failed to deserialize environment created event");
                    return;
                }

                _logger.LogInformation("Deserialized EnvironmentId: {EnvironmentId}", environmentEvent.EnvironmentId);
                _logger.LogInformation("Deserialized Name: {Name}", environmentEvent.Name);

                _logger.LogInformation("Processing environment.created event for Environment: {EnvironmentId}", environmentEvent.EnvironmentId);

                using var scope = _serviceProvider.CreateScope();
                var chatService = scope.ServiceProvider.GetRequiredService<IChatService>();

                Guid environmentGuid;
                if (string.IsNullOrEmpty(environmentEvent.EnvironmentId))
                {
                    _logger.LogWarning("EnvironmentId is null or empty, skipping chat creation");
                    return;
                }

                if (!Guid.TryParse(environmentEvent.EnvironmentId, out environmentGuid))
                {
                    _logger.LogError("Failed to parse EnvironmentId: {EnvironmentId}", environmentEvent.EnvironmentId);
                    return;
                }

                var createChatRequest = new CreateChatRequestDto
                {
                    Titre = $"General - {environmentEvent.Name}",
                    Description = $"Chat général pour l'environnement {environmentEvent.Name}",
                    ChatType = "General",
                    EnvironmentId = environmentGuid,
                    ParticipantIds = new List<Guid>()
                };

                var createdChat = await chatService.CreateChatAsync(createChatRequest);

                _logger.LogInformation("Auto-created general chat {ChatId} for environment {EnvironmentId}",
                    createdChat.Id, environmentEvent.EnvironmentId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling environment.created event");
            }
        }

        private async Task HandleEnvironmentUserAddedAsync(string message)
        {
            try
            {
                _logger.LogInformation("Processing environment.user-added event");

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var userAddedEvent = JsonSerializer.Deserialize<EnvironmentUserAddedEvent>(message, options);

                if (userAddedEvent == null)
                {
                    _logger.LogWarning("Failed to deserialize environment.user-added event");
                    return;
                }

                _logger.LogInformation("User {UserId} added to Environment {EnvironmentId}",
                    userAddedEvent.UserId, userAddedEvent.EnvironmentId);

                using var scope = _serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                if (!Guid.TryParse(userAddedEvent.EnvironmentId, out var environmentGuid))
                {
                    _logger.LogError("Failed to parse EnvironmentId: {EnvironmentId}", userAddedEvent.EnvironmentId);
                    return;
                }

                if (!Guid.TryParse(userAddedEvent.UserId, out var userGuid))
                {
                    _logger.LogError("Failed to parse UserId: {UserId}", userAddedEvent.UserId);
                    return;
                }

                var generalChat = await dbContext.Chats
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.EnvironmentId == environmentGuid && c.ChatType == "General");

                if (generalChat == null)
                {
                    _logger.LogWarning("General chat not found for environment {EnvironmentId}", userAddedEvent.EnvironmentId);
                    return;
                }

                var existingParticipant = await dbContext.ChatParticipants
                    .AnyAsync(p => p.ChatId == generalChat.Id && p.UserId == userGuid);

                if (existingParticipant)
                {
                    _logger.LogInformation("User {UserId} is already a participant in chat {ChatId}", userAddedEvent.UserId, generalChat.Id);
                    return;
                }

                var newParticipant = new ChatParticipant
                {
                    Id = Guid.NewGuid(),
                    ChatId = generalChat.Id,
                    UserId = userGuid,
                    JoinedAt = DateTime.UtcNow
                };

                await dbContext.ChatParticipants.AddAsync(newParticipant);
                await dbContext.SaveChangesAsync();

                _logger.LogInformation("Added user {UserId} to general chat {ChatId} of environment {EnvironmentId}",
                    userAddedEvent.UserId, generalChat.Id, userAddedEvent.EnvironmentId);

                var userName = await GetUserDisplayNameAsync(userGuid);

                var systemMessage = new ChatMessage
                {
                    Id = Guid.NewGuid(),
                    ChatId = generalChat.Id,
                    SenderId = Guid.Empty,
                    Content = $"{userName} added to the environment",
                    SentAt = DateTime.UtcNow,
                    IsSystemMessage = true
                };

                await dbContext.Messages.AddAsync(systemMessage);
                await dbContext.SaveChangesAsync();

                _logger.LogInformation("System message created for user {UserId} ({UserName}) addition to chat {ChatId}",
                    userAddedEvent.UserId, userName, generalChat.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling environment.user-added event");
            }
        }

        private async Task HandleEnvironmentUserRemovedAsync(string message)
        {
            try
            {
                _logger.LogInformation("Processing environment.user-removed event");

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var userRemovedEvent = JsonSerializer.Deserialize<EnvironmentUserRemovedEvent>(message, options);

                if (userRemovedEvent == null)
                {
                    _logger.LogWarning("Failed to deserialize environment.user-removed event");
                    return;
                }

                _logger.LogInformation("User {UserId} removed from Environment {EnvironmentId}",
                    userRemovedEvent.UserId, userRemovedEvent.EnvironmentId);

                using var scope = _serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                if (!Guid.TryParse(userRemovedEvent.EnvironmentId, out var environmentGuid))
                {
                    _logger.LogError("Failed to parse EnvironmentId: {EnvironmentId}", userRemovedEvent.EnvironmentId);
                    return;
                }

                if (!Guid.TryParse(userRemovedEvent.UserId, out var userGuid))
                {
                    _logger.LogError("Failed to parse UserId: {UserId}", userRemovedEvent.UserId);
                    return;
                }

                var generalChat = await dbContext.Chats
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.EnvironmentId == environmentGuid && c.ChatType == "General");

                if (generalChat == null)
                {
                    _logger.LogWarning("General chat not found for environment {EnvironmentId}", userRemovedEvent.EnvironmentId);
                    return;
                }

                var participant = await dbContext.ChatParticipants
                    .FirstOrDefaultAsync(p => p.ChatId == generalChat.Id && p.UserId == userGuid);

                if (participant == null)
                {
                    _logger.LogInformation("User {UserId} is not a participant in chat {ChatId}", userRemovedEvent.UserId, generalChat.Id);
                    return;
                }

                dbContext.ChatParticipants.Remove(participant);
                await dbContext.SaveChangesAsync();

                _logger.LogInformation("Removed user {UserId} from general chat {ChatId} of environment {EnvironmentId}",
                    userRemovedEvent.UserId, generalChat.Id, userRemovedEvent.EnvironmentId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling environment.user-removed event");
            }
        }

        public override void Dispose()
        {
            _consumer?.Dispose();
            base.Dispose();
        }
    }

    public class UserDto
    {
        public Guid Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class EnvironmentCreatedEvent
    {
        public string EnvironmentId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class EnvironmentUserAddedEvent
    {
        public string EnvironmentId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string AddedBy { get; set; } = string.Empty;
        public DateTime AddedAt { get; set; }
    }

    public class EnvironmentUserRemovedEvent
    {
        public string EnvironmentId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string RemovedBy { get; set; } = string.Empty;
        public DateTime RemovedAt { get; set; }
    }
}
using DiscussionService.Services;
using DiscussionsService.Data;
using DiscussionsService.Hubs;
using DiscussionsService.Repositories;
using DiscussionsService.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 104857600; // 100 MB
});

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Discussions Service API",
        Version = "v1",
        Description = "Microservice for managing chats and messages with SignalR"
    });
});

// Database Configuration
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null
        )
    )
);

// SignalR
builder.Services.AddSignalR();

// Repository Pattern - Dependency Injection
builder.Services.AddScoped<IChatRepository, ChatRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();

// Service Layer - Dependency Injection
builder.Services.AddScoped<IChatService, ChatService>();

// File Storage Service
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

// Kafka Producer
builder.Services.AddSingleton<IEventProducer, KafkaProducer>();

// Kafka Consumer
builder.Services.AddHostedService<KafkaConsumer>();

// HttpClient pour appeler UserService
builder.Services.AddHttpClient("UserService", client =>
{
    client.BaseAddress = new Uri("http://localhost:5236");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// CORS Configuration
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy.WithOrigins(builder.Configuration["Cors:AllowedOrigins"]?.Split(',') ?? new[] { "http://localhost:4200" })
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // Important pour SignalR
    });
});

// Health Checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>("database");

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

//app.UseHttpsRedirection();

// Servir les fichiers statiques (pour accéder aux uploads)
app.UseStaticFiles();

// Configurer le serveur de fichiers pour le dossier uploads
var uploadsPath = Path.Combine(builder.Environment.WebRootPath, "uploads");
if (!Directory.Exists(uploadsPath))
{
    Directory.CreateDirectory(uploadsPath);
}

app.UseFileServer(new FileServerOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads",
    EnableDirectoryBrowsing = false
});

app.UseCors("AllowAngularApp");

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

// SignalR Hub mapping
app.MapHub<ChatHub>("/chathub");

// Database Migration on Startup
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        dbContext.Database.Migrate();
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating the database.");
    }
}

app.Run();
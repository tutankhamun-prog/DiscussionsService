using Microsoft.EntityFrameworkCore;
using DiscussionsService.Models;

namespace DiscussionsService.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Chat> Chats { get; set; }
        public DbSet<ChatParticipant> ChatParticipants { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<LastReadMessage> LastReadMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuration Chat
            modelBuilder.Entity<Chat>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.Titre)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(e => e.Description)
                    .HasMaxLength(500);

                entity.Property(e => e.ChatType)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.DateCreation)
                    .HasDefaultValueSql("GETUTCDATE()");

                //acclerer les recherches par environnement et equipe
                entity.HasIndex(e => e.EnvironmentId);
                entity.HasIndex(e => e.TeamId);
            });

            // Configuration ChatParticipant
            modelBuilder.Entity<ChatParticipant>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.JoinedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(e => e.Chat)
                    .WithMany(c => c.Participants)
                    .HasForeignKey(e => e.ChatId)
                    .OnDelete(DeleteBehavior.Cascade);

                // evite ykon user nfso kayn 2 fois f chat wa7d
                entity.HasIndex(e => new { e.ChatId, e.UserId })
                    .IsUnique();
            });

            // Configuration Message
            modelBuilder.Entity<Message>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Content)
                    .IsRequired();

                entity.Property(e => e.SentAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(e => e.Chat)
                    .WithMany(c => c.Messages)
                    .HasForeignKey(e => e.ChatId)
                    .OnDelete(DeleteBehavior.Cascade);

                //hna accelerer les recherches par chat, sender et date d envoi
                entity.HasIndex(e => e.ChatId);
                entity.HasIndex(e => e.SenderId);
                entity.HasIndex(e => e.SentAt);
            });

            // Configuration LastReadMessage
            modelBuilder.Entity<LastReadMessage>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.HasOne(e => e.Chat)
                    .WithMany()
                    .HasForeignKey(e => e.ChatId)
                    .OnDelete(DeleteBehavior.Cascade);

                // evite ykon user nfso kayn 2 fois f nfs chat
                entity.HasIndex(e => new { e.UserId, e.ChatId })
                    .IsUnique();

                // accelerer les recherches par user
                entity.HasIndex(e => e.UserId);
            });
        }
    }
}
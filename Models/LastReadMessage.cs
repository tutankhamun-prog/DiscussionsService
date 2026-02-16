using System.ComponentModel.DataAnnotations;

namespace DiscussionsService.Models
{
    public class LastReadMessage
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid UserId { get; set; }

        public Guid ChatId { get; set; }

        public DateTime LastReadAt { get; set; } = DateTime.UtcNow;

        public Chat Chat { get; set; } = null!;
    }
}
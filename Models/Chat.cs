using Confluent.Kafka;
using System.ComponentModel.DataAnnotations; //hadi 3la wd les annotations 
using System.ComponentModel.DataAnnotations.Schema; //primary key auto increment...

namespace DiscussionsService.Models
{
    public class Chat
    {
        [Key]  //cle primaire 
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]  //id unique katgenereh db automatiquement
        public Guid Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Titre { get; set; } = string.Empty;  //string.empty bach n evitew null exception

        [MaxLength(500)]
        public string? Description { get; set; }  //? bach t9dr tkoun null

        [Required]
        public string ChatType { get; set; } = "Private";

        public Guid? EnvironmentId { get; set; } // dik l3ba d general
        public Guid? TeamId { get; set; } // dik l3ba d l equipe 

        public DateTime DateCreation { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;  //soft delete 

        // Navigation property
        public ICollection<ChatParticipant> Participants { get; set; } = new List<ChatParticipant>();
        public ICollection<Message> Messages { get; set; } = new List<Message>();
    }
}
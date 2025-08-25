using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PaymentApi.Models
{
    public class User
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Guid Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Balance { get; set; } = 8.00m;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual ICollection<Payment> Payments { get; set; } = [];
        public virtual ICollection<AuthToken> AuthTokens { get; set; } = [];
    }
}
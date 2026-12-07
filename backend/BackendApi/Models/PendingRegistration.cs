using System.ComponentModel.DataAnnotations;

namespace BackendApi.Models
{
    public class PendingRegistration
    {
        [Key]
        public int Id { get; set; }

        //personal information
        [Required]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        //Official school identifier
        [Required]
        public string Identifier { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = string.Empty;

        //Academic ansd staff information
        public string? Department { get; set; }
        public string? Program { get; set; }
        public int? Year { get; set; }

        //Email verification 
        public string? VerificationCodeHash { get; set; }
        public DateTime? VerificationCodeExpiry { get; set; }
        public int VerificationAttempts { get; set; } = 0;
        public DateTime? VerificationLockedUntil { get; set; }
        public DateTime? LastVerificationEmailSentAt { get; set; }

        //Registration status
        public bool IsRegistered { get; set; } = false;
        public DateTime? RegisteredAt { get; set; }

        //Record creation 
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
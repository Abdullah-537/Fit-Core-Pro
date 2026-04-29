using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GYM_ABD.Models
{
    public class Payment
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid MemberId { get; set; }

        [Required]
        public decimal Amount { get; set; }

        [Required]
        [MaxLength(50)]
        public string PaymentMethod { get; set; }

        [Required]
        [MaxLength(50)]
        public string Status { get; set; }

        public DateTime PaymentDate { get; set; }

        [MaxLength(500)]
        public string Description { get; set; }

        public int? MembershipMonths { get; set; }

        public DateTime CreatedAt { get; set; }

        // NO [ForeignKey] attribute!
        public Member Member { get; set; }
    }
}
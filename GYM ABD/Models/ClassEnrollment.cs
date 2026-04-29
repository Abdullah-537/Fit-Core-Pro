using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GYM_ABD.Models
{
    public class ClassEnrollment
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid ClassId { get; set; }

        [Required]
        public Guid MemberId { get; set; }

        public DateTime EnrolledAt { get; set; }

        // NO [ForeignKey] attributes!
        public Class Class { get; set; }
        public Member Member { get; set; }
    }
}
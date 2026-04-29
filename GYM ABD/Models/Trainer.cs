using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GYM_ABD.Models
{
    public class Trainer
    {
        public Guid Id { get; set; }

        [Required]
        public Guid UserId { get; set; }

        [Required]
        [StringLength(200)]
        public string FullName { get; set; }

        [StringLength(200)]
        public string Specialization { get; set; }

        [Phone]
        [StringLength(20)]
        public string Phone { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }

        // Navigation properties (NO ForeignKey attributes!)
        public virtual ICollection<Member> AssignedMembers { get; set; }
        public virtual ICollection<Class> AssignedClasses { get; set; }

        // Note: User navigation is intentionally omitted as UserId is not configured as FK
    }
}
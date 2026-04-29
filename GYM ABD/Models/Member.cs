using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GYM_ABD.Models
{
    public class Member
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid UserId { get; set; }

        public Guid? TrainerId { get; set; }

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; }

        [MaxLength(20)]
        public string Phone { get; set; }

        [MaxLength(200)]
        public string Address { get; set; }

        // Add this property
        public DateTime DateOfBirth { get; set; }

        [MaxLength(50)]
        public string MembershipType { get; set; }

        public DateTime MembershipStart { get; set; }

        public DateTime MembershipEnd { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }

        // Navigation properties - NO [ForeignKey] attributes!
        public User User { get; set; }
        public Trainer Trainer { get; set; }
        public ICollection<ClassEnrollment> Enrollments { get; set; }
        public ICollection<Attendance> Attendances { get; set; }
        public ICollection<Payment> Payments { get; set; }
    }
}
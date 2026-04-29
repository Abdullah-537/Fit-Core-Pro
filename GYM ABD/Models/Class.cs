using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GYM_ABD.Models
{
    public class Class
    {
        public Guid Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; }

        [StringLength(1000)]
        public string Description { get; set; }

        [Required]
        public Guid TrainerId { get; set; }

        [Required]
        public DateTime ScheduleTime { get; set; }

        [Required]
        [Range(15, 300)]
        public int DurationMinutes { get; set; }

        [Required]
        [Range(1, 100)]
        public int Capacity { get; set; }

        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }

        // NO [ForeignKey] attribute!
        public virtual Trainer Trainer { get; set; }

        public virtual ICollection<ClassEnrollment> Enrollments { get; set; }
        public virtual ICollection<Attendance> Attendances { get; set; }
    }
}
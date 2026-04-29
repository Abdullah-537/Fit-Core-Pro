using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GYM_ABD.Models
{
    public class Attendance
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid MemberId { get; set; }

        public Guid? ClassId { get; set; }

        public DateTime Date { get; set; }
        public DateTime CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public DateTime CreatedAt { get; set; }

        // NO [ForeignKey] attributes!
        public Member Member { get; set; }
        public Class Class { get; set; }
    }
}
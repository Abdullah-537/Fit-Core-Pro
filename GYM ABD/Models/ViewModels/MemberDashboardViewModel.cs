// Models/ViewModels/MemberDashboardViewModel.cs
using GYM_ABD.Models;
using System.Collections.Generic;

namespace GYM_ABD.Models.ViewModels
{
    public class MemberDashboardViewModel
    {
        public Member MemberInfo { get; set; }
        public Trainer AssignedTrainer { get; set; }
        public int AttendanceThisMonth { get; set; }
        public int EnrolledClassesCount { get; set; }
        public string MembershipStatus { get; set; }
        public int DaysUntilExpiry { get; set; }

        public List<Class> UpcomingClasses { get; set; }
        public List<Attendance> RecentAttendance { get; set; }
        public List<Payment> PaymentHistory { get; set; }

        public Payment LastPayment { get; set; }
    }
}


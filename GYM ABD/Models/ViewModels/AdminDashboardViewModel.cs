// Models/ViewModels/AdminDashboardViewModel.cs
using GYM_ABD.Models;
using System.Collections.Generic;

namespace GYM_ABD.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalMembers { get; set; }
        public int ActiveMembers { get; set; }
        public int InactiveMembers { get; set; }
        public int TotalTrainers { get; set; }
        public int TodayAttendance { get; set; }
        public int UpcomingClasses { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public decimal TodayRevenue { get; set; }

        public List<Class> TodayClasses { get; set; }
        public List<Member> RecentMembers { get; set; }
        public List<Attendance> RecentAttendance { get; set; }

        public Dictionary<string, int> AttendanceTrend { get; set; }
        public Dictionary<string, decimal> RevenueTrend { get; set; }
    }

    public class ClassPopularity
    {
        public string ClassName { get; set; }
        public int TotalAttendance { get; set; }
        public double AverageAttendance { get; set; }
    }

    public class TrainerPerformance
    {
        public string TrainerName { get; set; }
        public int TotalSessions { get; set; }
        public double AverageAttendance { get; set; }
        public int AssignedMembers { get; set; }
    }
}


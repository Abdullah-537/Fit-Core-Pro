// Models/ViewModels/AnalyticsViewModel.cs
using System.Collections.Generic;

namespace GYM_ABD.Models.ViewModels
{
    public class AnalyticsViewModel
    {
        // Membership Analytics
        public Dictionary<string, int> MembershipGrowth { get; set; }
        public Dictionary<string, int> MembershipByType { get; set; }
        public double ChurnRate { get; set; }
        public double RetentionRate { get; set; }

        // Attendance Analytics
        public Dictionary<string, int> AttendanceTrend { get; set; }
        public Dictionary<string, int> PeakHours { get; set; }
        public List<ClassPopularity> PopularClasses { get; set; }

        // Trainer Analytics
        public List<TrainerPerformance> TrainerStats { get; set; }

        // Revenue Analytics
        public Dictionary<string, decimal> RevenueByMonth { get; set; }
        public Dictionary<string, decimal> RevenueByType { get; set; }
        public decimal AverageRevenuePerMember { get; set; }
        public double PaymentCompletionRate { get; set; }
    }

}
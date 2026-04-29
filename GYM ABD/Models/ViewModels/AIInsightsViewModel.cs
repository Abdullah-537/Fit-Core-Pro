// Models/ViewModels/AIInsightsViewModel.cs
using System.Collections.Generic;

namespace GYM_ABD.Models.ViewModels
{
    public class AIInsightsViewModel
    {
        public List<MemberChurnPrediction> ChurnPredictions { get; set; }
        public List<ClassDemandForecast> DemandForecasts { get; set; }
        public List<string> Recommendations { get; set; }
        public Dictionary<string, int> AttendanceForecast { get; set; }
    }

    public class MemberChurnPrediction
    {
        public Guid MemberId { get; set; }
        public string MemberName { get; set; }
        public double ChurnRisk { get; set; }
        public string RiskLevel { get; set; } // Low, Medium, High
        public List<string> Factors { get; set; }
    }

    public class ClassDemandForecast
    {
        public string ClassName { get; set; }
        public int PredictedAttendance { get; set; }
        public string TimeSlot { get; set; }
        public string Recommendation { get; set; }
    }
}
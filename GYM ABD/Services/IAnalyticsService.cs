using GYM_ABD.Models.ViewModels;

namespace GYM_ABD.Services
{
    public interface IAnalyticsService
    {
        Task<AnalyticsViewModel> GetAnalyticsDataAsync();
        Task<Dictionary<string, int>> GetMembershipGrowthAsync();
        Task<Dictionary<string, int>> GetMembershipByTypeAsync();
        Task<Dictionary<string, int>> GetAttendanceTrendAsync();
        Task<Dictionary<string, int>> GetPeakHoursAsync();
        Task<List<ClassPopularity>> GetPopularClassesAsync();
        Task<List<TrainerPerformance>> GetTrainerPerformanceAsync();
        Task<Dictionary<string, decimal>> GetRevenueByMonthAsync();
        Task<Dictionary<string, decimal>> GetRevenueByTypeAsync();
        Task<double> CalculateChurnRateAsync();
        Task<double> CalculateRetentionRateAsync();
        Task<decimal> GetAverageRevenuePerMemberAsync();
        Task<double> GetPaymentCompletionRateAsync();
    }
}
using GYM_ABD.Models.ViewModels;

namespace GYM_ABD.Services
{
    public interface IAIService
    {
        Task<AIInsightsViewModel> GetAIInsightsAsync();
        Task<List<MemberChurnPrediction>> PredictChurnRiskAsync();
        Task<List<ClassDemandForecast>> ForecastClassDemandAsync();
        Task<List<string>> GenerateRecommendationsAsync();
        Task<Dictionary<string, int>> ForecastAttendanceAsync();
    }
}
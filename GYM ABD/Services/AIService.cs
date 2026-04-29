using Microsoft.EntityFrameworkCore;
using GYM_ABD.Data;
using GYM_ABD.Models.ViewModels;

namespace GYM_ABD.Services
{
    public class AIService : IAIService
    {
        private readonly GymDbContext _context;

        public AIService(GymDbContext context)
        {
            _context = context;
        }

        public async Task<AIInsightsViewModel> GetAIInsightsAsync()
        {
            return new AIInsightsViewModel
            {
                ChurnPredictions = await PredictChurnRiskAsync(),
                DemandForecasts = await ForecastClassDemandAsync(),
                Recommendations = await GenerateRecommendationsAsync(),
                AttendanceForecast = await ForecastAttendanceAsync()
            };
        }

        public async Task<List<MemberChurnPrediction>> PredictChurnRiskAsync()
        {
            var members = await _context.Members
                .Include(m => m.Trainer)
                .Where(m => m.IsActive)
                .ToListAsync();

            var predictions = new List<MemberChurnPrediction>();
            var thirtyDaysAgo = DateTime.Now.AddDays(-30);

            foreach (var member in members)
            {
                var attendanceCount = await _context.Attendances
                    .CountAsync(a => a.MemberId == member.Id && a.Date >= thirtyDaysAgo);

                var lastPayment = await _context.Payments
                    .Where(p => p.MemberId == member.Id)
                    .OrderByDescending(p => p.PaymentDate)
                    .FirstOrDefaultAsync();

                var factors = new List<string>();
                double riskScore = 0;

                // Low attendance
                if (attendanceCount < 4)
                {
                    riskScore += 30;
                    factors.Add("Low attendance in last 30 days");
                }

                // Membership expiring soon
                var daysUntilExpiry = (member.MembershipEnd - DateTime.Now).Days;
                if (daysUntilExpiry <= 7 && daysUntilExpiry > 0)
                {
                    riskScore += 25;
                    factors.Add("Membership expiring soon");
                }

                // No recent payment
                if (lastPayment == null || (DateTime.Now - lastPayment.PaymentDate).Days > 60)
                {
                    riskScore += 20;
                    factors.Add("No recent payments");
                }

                // No assigned trainer
                if (member.TrainerId == null)
                {
                    riskScore += 15;
                    factors.Add("No assigned trainer");
                }

                // Not enrolled in classes
                var enrollmentCount = await _context.ClassEnrollments
                    .CountAsync(e => e.MemberId == member.Id);

                if (enrollmentCount == 0)
                {
                    riskScore += 10;
                    factors.Add("Not enrolled in any classes");
                }

                if (riskScore > 30)
                {
                    string riskLevel = riskScore >= 60 ? "High" : riskScore >= 40 ? "Medium" : "Low";

                    predictions.Add(new MemberChurnPrediction
                    {
                        MemberId = member.Id,
                        MemberName = member.FullName,
                        ChurnRisk = Math.Min(riskScore, 100),
                        RiskLevel = riskLevel,
                        Factors = factors
                    });
                }
            }

            return predictions.OrderByDescending(p => p.ChurnRisk).Take(20).ToList();
        }

        public async Task<List<ClassDemandForecast>> ForecastClassDemandAsync()
        {
            var classes = await _context.Classes
                .Include(c => c.Enrollments)
                .Include(c => c.Trainer)
                .Where(c => c.IsActive && c.ScheduleTime > DateTime.Now)
                .ToListAsync();

            var forecasts = new List<ClassDemandForecast>();

            foreach (var cls in classes)
            {
                var historicalAttendance = await _context.Attendances
                    .Where(a => a.ClassId == cls.Id)
                    .CountAsync();

                var enrollmentCount = cls.Enrollments?.Count ?? 0;
                var utilizationRate = cls.Capacity > 0 ? (double)enrollmentCount / cls.Capacity : 0;

                int predictedAttendance = (int)(enrollmentCount * 0.85); // Assume 85% show-up rate
                string recommendation = "";

                if (utilizationRate >= 0.9)
                {
                    recommendation = "High demand - Consider adding another session";
                }
                else if (utilizationRate < 0.3)
                {
                    recommendation = "Low demand - Consider marketing or rescheduling";
                }
                else
                {
                    recommendation = "Optimal capacity";
                }

                forecasts.Add(new ClassDemandForecast
                {
                    ClassName = cls.Name,
                    PredictedAttendance = predictedAttendance,
                    TimeSlot = cls.ScheduleTime.ToString("ddd, MMM dd - hh:mm tt"),
                    Recommendation = recommendation
                });
            }

            return forecasts.OrderByDescending(f => f.PredictedAttendance).Take(10).ToList();
        }

        public async Task<List<string>> GenerateRecommendationsAsync()
        {
            var recommendations = new List<string>();

            // Check membership expiring
            var expiringMembers = await _context.Members
                .CountAsync(m => m.IsActive && m.MembershipEnd <= DateTime.Now.AddDays(7));

            if (expiringMembers > 0)
            {
                recommendations.Add($"{expiringMembers} memberships expiring in the next 7 days - Send renewal reminders");
            }

            // Check low attendance
            var thirtyDaysAgo = DateTime.Now.AddDays(-30);
            var lowAttendanceMembers = await _context.Members
                .Where(m => m.IsActive)
                .Select(m => new
                {
                    Member = m,
                    AttendanceCount = _context.Attendances
                        .Count(a => a.MemberId == m.Id && a.Date >= thirtyDaysAgo)
                })
                .Where(x => x.AttendanceCount < 4)
                .CountAsync();

            if (lowAttendanceMembers > 0)
            {
                recommendations.Add($"{lowAttendanceMembers} members with low attendance - Consider engagement campaigns");
            }

            // Check class utilization
            var underutilizedClasses = await _context.Classes
                .Include(c => c.Enrollments)
                .Where(c => c.IsActive && c.ScheduleTime > DateTime.Now)
                .Select(c => new
                {
                    Class = c,
                    Utilization = c.Capacity > 0 ? (double)c.Enrollments.Count / c.Capacity : 0
                })
                .Where(x => x.Utilization < 0.3)
                .CountAsync();

            if (underutilizedClasses > 0)
            {
                recommendations.Add($"{underutilizedClasses} classes with low enrollment - Review scheduling and marketing");
            }

            // Check pending payments
            var pendingPayments = await _context.Payments
                .CountAsync(p => p.Status == "pending");

            if (pendingPayments > 0)
            {
                recommendations.Add($"{pendingPayments} pending payments - Follow up with members");
            }

            // Peak hours analysis
            var peakHourAttendances = await _context.Attendances
                .Where(a => a.Date >= DateTime.Today.AddDays(-30))
                .ToListAsync();

            var peakHour = peakHourAttendances
                .GroupBy(a => a.CheckInTime.Hour)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            if (peakHour != null)
            {
                recommendations.Add($"Peak attendance hour: {peakHour.Key}:00 - Consider additional staff during this time");
            }

            return recommendations;
        }

        public async Task<Dictionary<string, int>> ForecastAttendanceAsync()
        {
            var forecast = new Dictionary<string, int>();
            var historicalData = new Dictionary<string, List<int>>();

            // Get last 4 weeks of attendance
            for (int week = 0; week < 4; week++)
            {
                for (int day = 0; day < 7; day++)
                {
                    var date = DateTime.Today.AddDays(-(week * 7 + day));
                    var dayName = date.DayOfWeek.ToString();

                    var count = await _context.Attendances
                        .CountAsync(a => a.Date.Date == date);

                    if (!historicalData.ContainsKey(dayName))
                    {
                        historicalData[dayName] = new List<int>();
                    }
                    historicalData[dayName].Add(count);
                }
            }

            // Forecast next 7 days based on average
            for (int i = 0; i < 7; i++)
            {
                var futureDate = DateTime.Today.AddDays(i);
                var dayName = futureDate.DayOfWeek.ToString();

                if (historicalData.ContainsKey(dayName) && historicalData[dayName].Any())
                {
                    var avgAttendance = (int)historicalData[dayName].Average();
                    forecast[futureDate.ToString("MMM dd")] = avgAttendance;
                }
                else
                {
                    forecast[futureDate.ToString("MMM dd")] = 0;
                }
            }

            return forecast;
        }
    }
}
using Microsoft.EntityFrameworkCore;
using GYM_ABD.Data;
using GYM_ABD.Models.ViewModels;

namespace GYM_ABD.Services
{
    public class AnalyticsService : IAnalyticsService
    {
        private readonly GymDbContext _context;

        public AnalyticsService(GymDbContext context)
        {
            _context = context;
        }

        public async Task<AnalyticsViewModel> GetAnalyticsDataAsync()
        {
            return new AnalyticsViewModel
            {
                MembershipGrowth = await GetMembershipGrowthAsync(),
                MembershipByType = await GetMembershipByTypeAsync(),
                ChurnRate = await CalculateChurnRateAsync(),
                RetentionRate = await CalculateRetentionRateAsync(),
                AttendanceTrend = await GetAttendanceTrendAsync(),
                PeakHours = await GetPeakHoursAsync(),
                PopularClasses = await GetPopularClassesAsync(),
                TrainerStats = await GetTrainerPerformanceAsync(),
                RevenueByMonth = await GetRevenueByMonthAsync(),
                RevenueByType = await GetRevenueByTypeAsync(),
                AverageRevenuePerMember = await GetAverageRevenuePerMemberAsync(),
                PaymentCompletionRate = await GetPaymentCompletionRateAsync()
            };
        }

        public async Task<Dictionary<string, int>> GetMembershipGrowthAsync()
        {
            var result = new Dictionary<string, int>();
            var startDate = DateTime.Now.AddMonths(-11);

            for (int i = 0; i < 12; i++)
            {
                var monthStart = startDate.AddMonths(i);
                var monthEnd = monthStart.AddMonths(1);

                var count = await _context.Members
                    .CountAsync(m => m.CreatedAt >= monthStart && m.CreatedAt < monthEnd);

                result[monthStart.ToString("MMM yyyy")] = count;
            }

            return result;
        }

        public async Task<Dictionary<string, int>> GetMembershipByTypeAsync()
        {
            var members = await _context.Members.ToListAsync();

            return members
                .GroupBy(m => m.MembershipType)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        public async Task<Dictionary<string, int>> GetAttendanceTrendAsync()
        {
            var result = new Dictionary<string, int>();
            var startDate = DateTime.Today.AddDays(-29);

            for (int i = 0; i < 30; i++)
            {
                var date = startDate.AddDays(i);
                var count = await _context.Attendances
                    .CountAsync(a => a.Date.Date == date);

                result[date.ToString("MMM dd")] = count;
            }

            return result;
        }

        public async Task<Dictionary<string, int>> GetPeakHoursAsync()
        {
            var attendances = await _context.Attendances
                .Where(a => a.Date >= DateTime.Today.AddDays(-30))
                .ToListAsync();

            var hourlyDistribution = attendances
                .GroupBy(a => a.CheckInTime.Hour)
                .OrderBy(g => g.Key)
                .ToDictionary(
                    g => $"{g.Key}:00",
                    g => g.Count()
                );

            return hourlyDistribution;
        }

        public async Task<List<ClassPopularity>> GetPopularClassesAsync()
        {
            var classes = await _context.Classes
                .Include(c => c.Enrollments)
                .Where(c => c.IsActive)
                .ToListAsync();

            var attendanceCounts = await _context.Attendances
                .Where(a => a.ClassId != null)
                .GroupBy(a => a.ClassId)
                .Select(g => new { ClassId = g.Key, Count = g.Count() })
                .ToListAsync();

            return classes.Select(c =>
            {
                var attendance = attendanceCounts.FirstOrDefault(a => a.ClassId == c.Id);
                return new ClassPopularity
                {
                    ClassName = c.Name,
                    TotalAttendance = attendance?.Count ?? 0,
                    AverageAttendance = attendance != null ? Math.Round((double)attendance.Count / 4, 2) : 0
                };
            })
            .OrderByDescending(c => c.TotalAttendance)
            .Take(10)
            .ToList();
        }

        public async Task<List<TrainerPerformance>> GetTrainerPerformanceAsync()
        {
            var trainers = await _context.Trainers
                .Include(t => t.AssignedClasses)
                .Include(t => t.AssignedMembers)
                .Where(t => t.IsActive)
                .ToListAsync();

            var trainerStats = new List<TrainerPerformance>();

            foreach (var trainer in trainers)
            {
                var totalSessions = await _context.Classes
                    .CountAsync(c => c.TrainerId == trainer.Id && c.ScheduleTime < DateTime.Now);

                var totalAttendance = await _context.Attendances
                    .Where(a => a.Class != null && a.Class.TrainerId == trainer.Id)
                    .CountAsync();

                trainerStats.Add(new TrainerPerformance
                {
                    TrainerName = trainer.FullName,
                    TotalSessions = totalSessions,
                    AverageAttendance = totalSessions > 0 ? Math.Round((double)totalAttendance / totalSessions, 2) : 0,
                    AssignedMembers = trainer.AssignedMembers?.Count ?? 0
                });
            }

            return trainerStats.OrderByDescending(t => t.TotalSessions).ToList();
        }

        public async Task<Dictionary<string, decimal>> GetRevenueByMonthAsync()
        {
            var result = new Dictionary<string, decimal>();
            var startDate = DateTime.Now.AddMonths(-11);

            for (int i = 0; i < 12; i++)
            {
                var monthStart = startDate.AddMonths(i);
                var monthEnd = monthStart.AddMonths(1);

                var revenue = await _context.Payments
                    .Where(p => p.PaymentDate >= monthStart && p.PaymentDate < monthEnd && p.Status == "paid")
                    .SumAsync(p => (decimal?)p.Amount) ?? 0;

                result[monthStart.ToString("MMM yyyy")] = revenue;
            }

            return result;
        }

        public async Task<Dictionary<string, decimal>> GetRevenueByTypeAsync()
        {
            var payments = await _context.Payments
                .Include(p => p.Member)
                .Where(p => p.Status == "paid")
                .ToListAsync();

            return payments
                .GroupBy(p => p.Member.MembershipType)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(p => p.Amount)
                );
        }

        public async Task<double> CalculateChurnRateAsync()
        {
            var startOfMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var endOfMonth = startOfMonth.AddMonths(1);

            var totalMembersStart = await _context.Members
                .CountAsync(m => m.CreatedAt < startOfMonth);

            if (totalMembersStart == 0) return 0;

            var churnedMembers = await _context.Members
                .CountAsync(m => m.MembershipEnd >= startOfMonth &&
                                 m.MembershipEnd < endOfMonth &&
                                 !m.IsActive);

            return Math.Round((double)churnedMembers / totalMembersStart * 100, 2);
        }

        public async Task<double> CalculateRetentionRateAsync()
        {
            var churnRate = await CalculateChurnRateAsync();
            return Math.Round(100 - churnRate, 2);
        }

        public async Task<decimal> GetAverageRevenuePerMemberAsync()
        {
            var totalMembers = await _context.Members.CountAsync();
            if (totalMembers == 0) return 0;

            var totalRevenue = await _context.Payments
                .Where(p => p.Status == "paid")
                .SumAsync(p => (decimal?)p.Amount) ?? 0;

            return Math.Round(totalRevenue / totalMembers, 2);
        }

        public async Task<double> GetPaymentCompletionRateAsync()
        {
            var totalPayments = await _context.Payments.CountAsync();
            if (totalPayments == 0) return 0;

            var paidPayments = await _context.Payments.CountAsync(p => p.Status == "paid");

            return Math.Round((double)paidPayments / totalPayments * 100, 2);
        }
    }
}
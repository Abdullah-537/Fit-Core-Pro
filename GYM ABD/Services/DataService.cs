using Microsoft.EntityFrameworkCore;
using GYM_ABD.Data;
using GYM_ABD.Models;
using GYM_ABD.Models.ViewModels;
using System.Security.Cryptography;
using System.Text;

namespace GYM_ABD.Services
{
    public class DataService : ISupabaseService
    {
        private readonly GymDbContext _context;
        private readonly ILogger<DataService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public DataService(GymDbContext context, IHttpContextAccessor httpContextAccessor, ILogger<DataService> logger)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        // Helper method for password hashing
        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        public async Task<(bool success, string userId, string role)> LoginAsync(string email, string password)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

                if (user == null)
                {
                    _logger?.LogWarning($"User not found: {email}");
                    return (false, null, null);
                }

                var hashedPassword = HashPassword(password);

                // TEMPORARY DEBUG - REMOVE AFTER FIXING
                _logger?.LogInformation($"Email: {email}");
                _logger?.LogInformation($"Input Password: {password}");
                _logger?.LogInformation($"Input Hash (full): {hashedPassword}");
                _logger?.LogInformation($"Stored Hash (full): {user.PasswordHash}");
                _logger?.LogInformation($"Match: {user.PasswordHash == hashedPassword}");

                if (user.PasswordHash != hashedPassword)
                {
                    return (false, null, null);
                }

                return (true, user.Id.ToString(), user.Role);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Exception during login for {email}");
                throw;
            }
        }

        // Replace the RegisterAsync method in DataService.cs with this fixed version

        public async Task<(bool success, string message)> RegisterAsync(RegisterViewModel model)
        {
            try
            {
                _logger?.LogInformation($"=== REGISTRATION ATTEMPT FOR: {model.Email} ===");

                // Check if email exists
                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
                if (existingUser != null)
                {
                    _logger?.LogWarning($"Email already exists: {model.Email}");
                    return (false, "Email already exists");
                }

                _logger?.LogInformation("Creating new user...");

                // Create user
                var user = new User
                {
                    Id = Guid.NewGuid(),
                    Email = model.Email,
                    PasswordHash = HashPassword(model.Password),
                    Role = model.Role,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                _logger?.LogInformation($"User added to context. ID: {user.Id}, Role: {user.Role}");

                // Add role-specific entity
                if (model.Role == "member")
                {
                    _logger?.LogInformation("Creating member record...");
                    var member = new Member
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        FullName = model.FullName,
                        Phone = model.Phone,
                        Address = model.Address ?? "Not provided",
                        DateOfBirth = model.DateOfBirth ?? DateTime.Now.AddYears(-25), // Default if not provided
                        MembershipType = "Basic",
                        MembershipStart = DateTime.UtcNow,
                        MembershipEnd = DateTime.UtcNow.AddMonths(1),
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Members.Add(member);
                    _logger?.LogInformation($"Member added to context. ID: {member.Id}");
                }
                else if (model.Role == "trainer")
                {
                    _logger?.LogInformation("Creating trainer record...");
                    var trainer = new Trainer
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        FullName = model.FullName,
                        Phone = model.Phone,
                        Specialization = model.Specialization ?? "General Fitness",
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Trainers.Add(trainer);
                    _logger?.LogInformation($"Trainer added to context. ID: {trainer.Id}");
                }

                _logger?.LogInformation("Saving changes to database...");
                var rowsAffected = await _context.SaveChangesAsync();
                _logger?.LogInformation($"✅ SUCCESS! Rows affected: {rowsAffected}");

                return (true, "Registration successful");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"❌ REGISTRATION FAILED for {model.Email}");
                _logger?.LogError($"Exception Type: {ex.GetType().Name}");
                _logger?.LogError($"Message: {ex.Message}");
                _logger?.LogError($"InnerException: {ex.InnerException?.Message}");
                _logger?.LogError($"StackTrace: {ex.StackTrace}");

                return (false, $"Registration failed: {ex.Message}");
            }
        }
        public Task SignOutAsync()
        {
            _httpContextAccessor.HttpContext?.Session.Clear();
            return Task.CompletedTask;
        }

        // ========================================
        // USER MANAGEMENT
        // ========================================

        public async Task<User> GetUserByIdAsync(Guid userId)
        {
            return await _context.Users.FindAsync(userId);
        }

        public async Task<User> GetUserByEmailAsync(string email)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task UpdateUserAsync(User user)
        {
            var existingUser = await _context.Users.FindAsync(user.Id);
            if (existingUser != null)
            {
                existingUser.Email = user.Email;
                existingUser.Role = user.Role;
                await _context.SaveChangesAsync();
                _logger?.LogInformation($"User {user.Id} updated successfully");
            }
        }

        public async Task UpdatePasswordAsync(Guid userId, string newPassword)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                user.PasswordHash = HashPassword(newPassword);
                await _context.SaveChangesAsync();
                _logger?.LogInformation($"Password updated for user {userId}");
            }
        }

        // ========================================
        // MEMBER OPERATIONS
        // ========================================

        public async Task<Member> GetMemberByUserIdAsync(Guid userId)
        {
            return await _context.Members
                .Include(m => m.Trainer)
                .FirstOrDefaultAsync(m => m.UserId == userId);
        }

        public async Task<Member> GetMemberByIdAsync(Guid memberId)
        {
            return await _context.Members
                .Include(m => m.Trainer)
                .FirstOrDefaultAsync(m => m.Id == memberId);
        }

        public async Task<List<Member>> GetAllMembersAsync()
        {
            return await _context.Members
                .Include(m => m.Trainer)
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();
        }

        public async Task<Member> CreateMemberAsync(Member member)
        {
            member.Id = Guid.NewGuid();
            member.CreatedAt = DateTime.UtcNow;
            _context.Members.Add(member);
            await _context.SaveChangesAsync();
            return member;
        }

        public async Task<Member> UpdateMemberAsync(Member member)
        {
            _context.Members.Update(member);
            await _context.SaveChangesAsync();
            return member;
        }

        public async Task<bool> DeleteMemberAsync(Guid memberId)
        {
            var member = await _context.Members.FindAsync(memberId);
            if (member == null) return false;

            _context.Members.Remove(member);
            await _context.SaveChangesAsync();
            return true;
        }

        // ========================================
        // TRAINER OPERATIONS
        // ========================================

        public async Task<Trainer> GetTrainerByUserIdAsync(Guid userId)
        {
            return await _context.Trainers
                .Include(t => t.AssignedMembers)
                .Include(t => t.AssignedClasses)
                .FirstOrDefaultAsync(t => t.UserId == userId);
        }

        public async Task<Trainer> GetTrainerByIdAsync(Guid trainerId)
        {
            return await _context.Trainers
                .Include(t => t.AssignedMembers)
                .Include(t => t.AssignedClasses)
                .FirstOrDefaultAsync(t => t.Id == trainerId);
        }

        public async Task<List<Trainer>> GetAllTrainersAsync()
        {
            return await _context.Trainers
                .Include(t => t.AssignedMembers)
                .ToListAsync();
        }

        public async Task<Trainer> CreateTrainerAsync(Trainer trainer)
        {
            trainer.Id = Guid.NewGuid();
            trainer.CreatedAt = DateTime.UtcNow;
            _context.Trainers.Add(trainer);
            await _context.SaveChangesAsync();
            return trainer;
        }

        public async Task<Trainer> UpdateTrainerAsync(Trainer trainer)
        {
            var existingTrainer = await _context.Trainers.FindAsync(trainer.Id);
            if (existingTrainer != null)
            {
                existingTrainer.FullName = trainer.FullName;
                existingTrainer.Phone = trainer.Phone;
                existingTrainer.Specialization = trainer.Specialization;
                existingTrainer.IsActive = trainer.IsActive;

                await _context.SaveChangesAsync();
                _logger?.LogInformation($"Trainer {trainer.Id} updated successfully");

                return existingTrainer;
            }
            return trainer;
        }

        public async Task<bool> DeleteTrainerAsync(Guid trainerId)
        {
            var trainer = await _context.Trainers.FindAsync(trainerId);
            if (trainer == null) return false;

            _context.Trainers.Remove(trainer);
            await _context.SaveChangesAsync();
            return true;
        }

        // ========================================
        // CLASS OPERATIONS
        // ========================================

        public async Task<List<Class>> GetAllClassesAsync()
        {
            return await _context.Classes
                .Include(c => c.Trainer)
                .Include(c => c.Enrollments)
                .OrderBy(c => c.ScheduleTime)
                .ToListAsync();
        }

        public async Task<List<Class>> GetClassesByTrainerIdAsync(Guid trainerId)
        {
            return await _context.Classes
                .Include(c => c.Enrollments)
                .Where(c => c.TrainerId == trainerId)
                .OrderBy(c => c.ScheduleTime)
                .ToListAsync();
        }

        public async Task<List<Class>> GetUpcomingClassesAsync()
        {
            return await _context.Classes
                .Include(c => c.Trainer)
                .Where(c => c.ScheduleTime > DateTime.Now && c.IsActive)
                .OrderBy(c => c.ScheduleTime)
                .ToListAsync();
        }

        public async Task<Class> GetClassByIdAsync(Guid classId)
        {
            return await _context.Classes
                .Include(c => c.Trainer)
                .Include(c => c.Enrollments)
                    .ThenInclude(e => e.Member)
                .FirstOrDefaultAsync(c => c.Id == classId);
        }

        public async Task<Class> CreateClassAsync(Class classModel)
        {
            classModel.Id = Guid.NewGuid();
            classModel.CreatedAt = DateTime.UtcNow;
            classModel.IsActive = true;
            _context.Classes.Add(classModel);
            await _context.SaveChangesAsync();
            return classModel;
        }

        public async Task<Class> UpdateClassAsync(Class classModel)
        {
            _context.Classes.Update(classModel);
            await _context.SaveChangesAsync();
            return classModel;
        }

        public async Task<bool> DeleteClassAsync(Guid classId)
        {
            var classModel = await _context.Classes.FindAsync(classId);
            if (classModel == null) return false;

            _context.Classes.Remove(classModel);
            await _context.SaveChangesAsync();
            return true;
        }

        // ========================================
        // ENROLLMENT OPERATIONS
        // ========================================

        public async Task<ClassEnrollment> EnrollMemberInClassAsync(Guid classId, Guid memberId)
        {
            // Check if already enrolled
            var existingEnrollment = await _context.ClassEnrollments
                .FirstOrDefaultAsync(e => e.ClassId == classId && e.MemberId == memberId);

            if (existingEnrollment != null)
                return existingEnrollment;

            var enrollment = new ClassEnrollment
            {
                Id = Guid.NewGuid(),
                ClassId = classId,
                MemberId = memberId,
                EnrolledAt = DateTime.UtcNow
            };

            _context.ClassEnrollments.Add(enrollment);
            await _context.SaveChangesAsync();
            return enrollment;
        }

        public async Task<bool> UnenrollMemberFromClassAsync(Guid enrollmentId)
        {
            var enrollment = await _context.ClassEnrollments.FindAsync(enrollmentId);
            if (enrollment == null) return false;

            _context.ClassEnrollments.Remove(enrollment);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<ClassEnrollment>> GetMemberEnrollmentsAsync(Guid memberId)
        {
            return await _context.ClassEnrollments
                .Include(e => e.Class)
                    .ThenInclude(c => c.Trainer)
                .Where(e => e.MemberId == memberId)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();
        }

        public async Task<List<ClassEnrollment>> GetClassEnrollmentsAsync(Guid classId)
        {
            return await _context.ClassEnrollments
                .Include(e => e.Member)
                .Where(e => e.ClassId == classId)
                .ToListAsync();
        }

        // ========================================
        // ATTENDANCE OPERATIONS
        // ========================================

        public async Task<List<Attendance>> GetAttendanceByMemberIdAsync(Guid memberId)
        {
            return await _context.Attendances
                .Include(a => a.Class)
                .Where(a => a.MemberId == memberId)
                .OrderByDescending(a => a.Date)
                .Take(20)
                .ToListAsync();
        }

        public async Task<List<Attendance>> GetTodayAttendanceAsync()
        {
            var today = DateTime.Today;
            return await _context.Attendances
                .Include(a => a.Member)
                .Include(a => a.Class)
                .Where(a => a.Date.Date == today)
                .OrderByDescending(a => a.CheckInTime)
                .ToListAsync();
        }

        public async Task<Attendance> CreateAttendanceAsync(Attendance attendance)
        {
            attendance.Id = Guid.NewGuid();
            attendance.Date = DateTime.Today;
            attendance.CheckInTime = DateTime.Now;
            attendance.CreatedAt = DateTime.UtcNow;

            _context.Attendances.Add(attendance);
            await _context.SaveChangesAsync();

            _logger?.LogInformation($"Attendance created for member {attendance.MemberId}");

            return attendance;
        }

        public async Task<Attendance> CheckInAsync(Guid memberId, Guid? classId)
        {
            var attendance = new Attendance
            {
                Id = Guid.NewGuid(),
                MemberId = memberId,
                ClassId = classId,
                CheckInTime = DateTime.Now,
                Date = DateTime.Today,
                CreatedAt = DateTime.UtcNow
            };

            _context.Attendances.Add(attendance);
            await _context.SaveChangesAsync();
            return attendance;
        }

        public async Task<Attendance> CheckOutAsync(Guid attendanceId)
        {
            var attendance = await _context.Attendances.FindAsync(attendanceId);
            if (attendance == null) return null;

            attendance.CheckOutTime = DateTime.Now;
            await _context.SaveChangesAsync();
            return attendance;
        }

        // ========================================
        // PAYMENT OPERATIONS
        // ========================================

        public async Task<List<Payment>> GetPaymentsByMemberIdAsync(Guid memberId)
        {
            return await _context.Payments
                .Where(p => p.MemberId == memberId)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();
        }

        public async Task<List<Payment>> GetAllPaymentsAsync()
        {
            return await _context.Payments
                .Include(p => p.Member)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();
        }

        public async Task<Payment> CreatePaymentAsync(Payment payment)
        {
            payment.Id = Guid.NewGuid();
            payment.CreatedAt = DateTime.UtcNow;
            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();
            return payment;
        }

        public async Task<Payment> UpdatePaymentAsync(Payment payment)
        {
            _context.Payments.Update(payment);
            await _context.SaveChangesAsync();
            return payment;
        }

        // ========================================
        // DASHBOARD DATA
        // ========================================

        public async Task<AdminDashboardViewModel> GetAdminDashboardDataAsync()
        {
            var today = DateTime.Today;
            var startOfMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

            return new AdminDashboardViewModel
            {
                TotalMembers = await _context.Members.CountAsync(),
                ActiveMembers = await _context.Members.CountAsync(m => m.IsActive),
                InactiveMembers = await _context.Members.CountAsync(m => !m.IsActive),
                TotalTrainers = await _context.Trainers.CountAsync(t => t.IsActive),
                TodayAttendance = await _context.Attendances.CountAsync(a => a.Date.Date == today),
                UpcomingClasses = await _context.Classes.CountAsync(c => c.ScheduleTime > DateTime.Now && c.IsActive),
                MonthlyRevenue = await _context.Payments
                    .Where(p => p.PaymentDate >= startOfMonth && p.Status == "paid")
                    .SumAsync(p => (decimal?)p.Amount) ?? 0,
                TodayRevenue = await _context.Payments
                    .Where(p => p.PaymentDate.Date == today && p.Status == "paid")
                    .SumAsync(p => (decimal?)p.Amount) ?? 0,
                TodayClasses = await _context.Classes
                    .Include(c => c.Trainer)
                    .Where(c => c.ScheduleTime.Date == today && c.IsActive)
                    .OrderBy(c => c.ScheduleTime)
                    .ToListAsync(),
                RecentMembers = await _context.Members
                    .Include(m => m.Trainer)
                    .OrderByDescending(m => m.CreatedAt)
                    .Take(5)
                    .ToListAsync(),
                RecentAttendance = await _context.Attendances
                    .Include(a => a.Member)
                    .Include(a => a.Class)
                    .OrderByDescending(a => a.CheckInTime)
                    .Take(10)
                    .ToListAsync(),
                AttendanceTrend = await GetLast7DaysAttendanceAsync(),
                RevenueTrend = await GetLast7DaysRevenueAsync()
            };
        }

        public async Task<MemberDashboardViewModel> GetMemberDashboardDataAsync(Guid userId)
        {
            var member = await GetMemberByUserIdAsync(userId);
            if (member == null) return null;

            var startOfMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var payments = await GetPaymentsByMemberIdAsync(member.Id);

            return new MemberDashboardViewModel
            {
                MemberInfo = member,
                AssignedTrainer = member.Trainer,
                AttendanceThisMonth = await _context.Attendances
                    .CountAsync(a => a.MemberId == member.Id && a.Date >= startOfMonth),
                EnrolledClassesCount = await _context.ClassEnrollments
                    .CountAsync(e => e.MemberId == member.Id),
                MembershipStatus = member.IsActive && member.MembershipEnd > DateTime.Now ? "Active" : "Expired",
                DaysUntilExpiry = member.MembershipEnd > DateTime.Now ? (member.MembershipEnd - DateTime.Now).Days : 0,
                UpcomingClasses = await _context.ClassEnrollments
                    .Where(e => e.MemberId == member.Id)
                    .Include(e => e.Class)
                        .ThenInclude(c => c.Trainer)
                    .Where(e => e.Class.ScheduleTime > DateTime.Now)
                    .OrderBy(e => e.Class.ScheduleTime)
                    .Select(e => e.Class)
                    .Take(5)
                    .ToListAsync(),
                RecentAttendance = await GetAttendanceByMemberIdAsync(member.Id),
                PaymentHistory = payments,
                LastPayment = payments.FirstOrDefault()
            };
        }

        public async Task<TrainerDashboardViewModel> GetTrainerDashboardDataAsync(Guid userId)
        {
            var trainer = await GetTrainerByUserIdAsync(userId);
            if (trainer == null) return null;

            var today = DateTime.Today;

            return new TrainerDashboardViewModel
            {
                TrainerInfo = trainer,
                AssignedMembersCount = await _context.Members.CountAsync(m => m.TrainerId == trainer.Id && m.IsActive),
                TodayClassesCount = await _context.Classes
                    .CountAsync(c => c.TrainerId == trainer.Id && c.ScheduleTime.Date == today && c.IsActive),
                TotalSessions = await _context.Classes
                    .CountAsync(c => c.TrainerId == trainer.Id && c.ScheduleTime < DateTime.Now),
                AssignedMembers = await _context.Members
                    .Where(m => m.TrainerId == trainer.Id && m.IsActive)
                    .OrderBy(m => m.FullName)
                    .ToListAsync(),
                UpcomingClasses = await _context.Classes
                    .Where(c => c.TrainerId == trainer.Id && c.ScheduleTime > DateTime.Now && c.IsActive)
                    .Include(c => c.Enrollments)
                    .OrderBy(c => c.ScheduleTime)
                    .Take(10)
                    .ToListAsync(),
                TodayClasses = await _context.Classes
                    .Where(c => c.TrainerId == trainer.Id && c.ScheduleTime.Date == today && c.IsActive)
                    .Include(c => c.Enrollments)
                    .OrderBy(c => c.ScheduleTime)
                    .ToListAsync(),
                WeeklySchedule = await GetTrainerWeeklyScheduleAsync(trainer.Id)
            };
        }

        // ========================================
        // HELPER METHODS
        // ========================================

        private async Task<Dictionary<string, int>> GetLast7DaysAttendanceAsync()
        {
            var result = new Dictionary<string, int>();
            for (int i = 6; i >= 0; i--)
            {
                var date = DateTime.Today.AddDays(-i);
                var count = await _context.Attendances.CountAsync(a => a.Date.Date == date);
                result[date.ToString("MMM dd")] = count;
            }
            return result;
        }

        private async Task<Dictionary<string, decimal>> GetLast7DaysRevenueAsync()
        {
            var result = new Dictionary<string, decimal>();
            for (int i = 6; i >= 0; i--)
            {
                var date = DateTime.Today.AddDays(-i);
                var revenue = await _context.Payments
                    .Where(p => p.PaymentDate.Date == date && p.Status == "paid")
                    .SumAsync(p => (decimal?)p.Amount) ?? 0;
                result[date.ToString("MMM dd")] = revenue;
            }
            return result;
        }

        private async Task<Dictionary<string, int>> GetTrainerWeeklyScheduleAsync(Guid trainerId)
        {
            var result = new Dictionary<string, int>();
            var daysOfWeek = new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

            foreach (var day in daysOfWeek)
            {
                result[day] = 0;
            }

            var classes = await _context.Classes
                .Where(c => c.TrainerId == trainerId && c.IsActive)
                .ToListAsync();

            foreach (var cls in classes)
            {
                var dayName = cls.ScheduleTime.DayOfWeek.ToString();
                if (result.ContainsKey(dayName))
                {
                    result[dayName]++;
                }
            }

            return result;
        }
    }
}
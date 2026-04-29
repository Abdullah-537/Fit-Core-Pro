using GYM_ABD.Models;
using GYM_ABD.Models.ViewModels;

namespace GYM_ABD.Services
{
    public interface ISupabaseService
    {
        // Authentication
        Task<(bool success, string userId, string role)> LoginAsync(string email, string password);
        Task<(bool success, string message)> RegisterAsync(RegisterViewModel model);
        Task SignOutAsync();

        // User Management
        Task<User> GetUserByIdAsync(Guid userId);
        Task<User> GetUserByEmailAsync(string email);
        Task UpdateUserAsync(User user);
        Task UpdatePasswordAsync(Guid userId, string newPassword);

        // Member Operations
        Task<Member> GetMemberByUserIdAsync(Guid userId);
        Task<List<Member>> GetAllMembersAsync();
        Task<Member> GetMemberByIdAsync(Guid memberId);
        Task<Member> CreateMemberAsync(Member member);
        Task<Member> UpdateMemberAsync(Member member);
        Task<bool> DeleteMemberAsync(Guid memberId);

        // Trainer Operations
        Task<Trainer> GetTrainerByUserIdAsync(Guid userId);
        Task<Trainer> GetTrainerByIdAsync(Guid trainerId);
        Task<List<Trainer>> GetAllTrainersAsync();
        Task<Trainer> CreateTrainerAsync(Trainer trainer);
        Task<Trainer> UpdateTrainerAsync(Trainer trainer);
        Task<bool> DeleteTrainerAsync(Guid trainerId);

        // Class Operations
        Task<List<Class>> GetAllClassesAsync();
        Task<List<Class>> GetClassesByTrainerIdAsync(Guid trainerId);
        Task<Class> GetClassByIdAsync(Guid classId);
        Task<Class> CreateClassAsync(Class classModel);
        Task<Class> UpdateClassAsync(Class classModel);
        Task<bool> DeleteClassAsync(Guid classId);
        Task<List<Class>> GetUpcomingClassesAsync();

        // Enrollment Operations
        Task<ClassEnrollment> EnrollMemberInClassAsync(Guid classId, Guid memberId);
        Task<bool> UnenrollMemberFromClassAsync(Guid enrollmentId);
        Task<List<ClassEnrollment>> GetMemberEnrollmentsAsync(Guid memberId);
        Task<List<ClassEnrollment>> GetClassEnrollmentsAsync(Guid classId);

        // Attendance Operations
        Task<List<Attendance>> GetAttendanceByMemberIdAsync(Guid memberId);
        Task<List<Attendance>> GetTodayAttendanceAsync();
        Task<Attendance> CreateAttendanceAsync(Attendance attendance);
        Task<Attendance> CheckInAsync(Guid memberId, Guid? classId);
        Task<Attendance> CheckOutAsync(Guid attendanceId);

        // Payment Operations
        Task<List<Payment>> GetPaymentsByMemberIdAsync(Guid memberId);
        Task<List<Payment>> GetAllPaymentsAsync();
        Task<Payment> CreatePaymentAsync(Payment payment);
        Task<Payment> UpdatePaymentAsync(Payment payment);

        // Dashboard Data
        Task<AdminDashboardViewModel> GetAdminDashboardDataAsync();
        Task<MemberDashboardViewModel> GetMemberDashboardDataAsync(Guid userId);
        Task<TrainerDashboardViewModel> GetTrainerDashboardDataAsync(Guid userId);
    }
}
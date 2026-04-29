using GYM_ABD.Models;
using GYM_ABD.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace GYM_ABD.Controllers
{
    public class MemberController : Controller
    {
        private readonly ISupabaseService _dataService;
        private readonly ILogger<MemberController> _logger;

        public MemberController(ISupabaseService dataService, ILogger<MemberController> logger)
        {
            _dataService = dataService;
            _logger = logger;
        }

        private bool CheckAuth()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "member";
        }

        private Guid GetCurrentUserId()
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            return Guid.Parse(userIdString);
        }

        public async Task<IActionResult> Dashboard()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var dashboardData = await _dataService.GetMemberDashboardDataAsync(userId);

                if (dashboardData == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found";
                    return RedirectToAction("Logout", "Account");
                }

                return View(dashboardData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading member dashboard");
                TempData["ErrorMessage"] = "Error loading dashboard data";
                return View();
            }
        }

        public async Task<IActionResult> Classes()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var member = await _dataService.GetMemberByUserIdAsync(userId);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found";
                    return View(new List<GYM_ABD.Models.Class>());
                }

                var classes = await _dataService.GetUpcomingClassesAsync();

                // Get enrolled class IDs
                var enrollments = await _dataService.GetMemberEnrollmentsAsync(member.Id);
                ViewBag.EnrolledClassIds = enrollments.Select(e => e.ClassId).ToList();

                return View(classes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading classes");
                TempData["ErrorMessage"] = "Error loading classes";
                return View(new List<GYM_ABD.Models.Class>());
            }
        }

        [HttpPost]
        public async Task<IActionResult> EnrollClass([FromBody] JsonElement data)
        {
            if (!CheckAuth())
                return Json(new { success = false, message = "Unauthorized" });

            try
            {
                var classId = Guid.Parse(data.GetProperty("classId").GetString());
                var userId = GetCurrentUserId();
                var member = await _dataService.GetMemberByUserIdAsync(userId);

                if (member == null)
                {
                    return Json(new { success = false, message = "Member profile not found" });
                }

                // Check if already enrolled
                var enrollments = await _dataService.GetMemberEnrollmentsAsync(member.Id);
                if (enrollments.Any(e => e.ClassId == classId))
                {
                    return Json(new { success = false, message = "Already enrolled in this class" });
                }

                // Enroll member
                await _dataService.EnrollMemberInClassAsync(classId, member.Id);

                _logger.LogInformation($"Member {member.Id} enrolled in class {classId}");
                return Json(new { success = true, message = "Successfully enrolled in class" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enrolling in class");
                return Json(new { success = false, message = "Error enrolling in class" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UnenrollClass([FromBody] JsonElement data)
        {
            if (!CheckAuth())
                return Json(new { success = false, message = "Unauthorized" });

            try
            {
                var classId = Guid.Parse(data.GetProperty("classId").GetString());
                var userId = GetCurrentUserId();
                var member = await _dataService.GetMemberByUserIdAsync(userId);

                if (member == null)
                {
                    return Json(new { success = false, message = "Member profile not found" });
                }

                // Find enrollment
                var enrollments = await _dataService.GetMemberEnrollmentsAsync(member.Id);
                var enrollment = enrollments.FirstOrDefault(e => e.ClassId == classId);

                if (enrollment == null)
                {
                    return Json(new { success = false, message = "Not enrolled in this class" });
                }

                // Unenroll member
                await _dataService.UnenrollMemberFromClassAsync(enrollment.Id);

                _logger.LogInformation($"Member {member.Id} unenrolled from class {classId}");
                return Json(new { success = true, message = "Successfully unenrolled from class" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unenrolling from class");
                return Json(new { success = false, message = "Error unenrolling from class" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> EnrollInClass(Guid classId)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var member = await _dataService.GetMemberByUserIdAsync(userId);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found";
                    return RedirectToAction("Classes");
                }

                await _dataService.EnrollMemberInClassAsync(classId, member.Id);
                TempData["SuccessMessage"] = "✅ Successfully enrolled in class!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enrolling in class");
                TempData["ErrorMessage"] = "❌ Error enrolling in class";
            }

            return RedirectToAction("Classes");
        }

        public async Task<IActionResult> MyClasses()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var member = await _dataService.GetMemberByUserIdAsync(userId);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found";
                    return View(new List<GYM_ABD.Models.ClassEnrollment>());
                }

                var enrollments = await _dataService.GetMemberEnrollmentsAsync(member.Id);
                return View(enrollments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading my classes");
                TempData["ErrorMessage"] = "Error loading your classes";
                return View(new List<GYM_ABD.Models.ClassEnrollment>());
            }
        }

        [HttpPost]
        public async Task<IActionResult> UnenrollFromClass(Guid enrollmentId)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                await _dataService.UnenrollMemberFromClassAsync(enrollmentId);
                TempData["SuccessMessage"] = "✅ Successfully unenrolled from class";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unenrolling from class");
                TempData["ErrorMessage"] = "❌ Error unenrolling from class";
            }

            return RedirectToAction("MyClasses");
        }

        public async Task<IActionResult> Attendance()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var member = await _dataService.GetMemberByUserIdAsync(userId);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found";
                    return View(new List<Attendance>());
                }

                var attendance = await _dataService.GetAttendanceByMemberIdAsync(member.Id);
                ViewBag.MemberInfo = member;
                return View(attendance);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading attendance");
                TempData["ErrorMessage"] = "Error loading attendance";
                return View(new List<Attendance>());
            }
        }

        public async Task<IActionResult> Payments()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var member = await _dataService.GetMemberByUserIdAsync(userId);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found";
                    return View(new List<Payment>());
                }

                var payments = await _dataService.GetPaymentsByMemberIdAsync(member.Id);
                ViewBag.MemberInfo = member;
                return View(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payments");
                TempData["ErrorMessage"] = "Error loading payments";
                return View(new List<Payment>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var member = await _dataService.GetMemberByUserIdAsync(userId);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found";
                    return RedirectToAction("Logout", "Account");
                }

                // Get user email
                var user = await _dataService.GetUserByIdAsync(userId);
                ViewBag.Email = user?.Email;

                return View(member);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading profile");
                TempData["ErrorMessage"] = "Error loading profile";
                return RedirectToAction("Dashboard");
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(Member model, string Email)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                model.UserId = userId;

                // Update member info
                await _dataService.UpdateMemberAsync(model);

                // Update email if changed
                if (!string.IsNullOrEmpty(Email))
                {
                    var user = await _dataService.GetUserByIdAsync(userId);
                    if (user != null && user.Email != Email)
                    {
                        user.Email = Email;
                        await _dataService.UpdateUserAsync(user);
                    }
                }

                TempData["SuccessMessage"] = "✅ Profile updated successfully!";
                _logger.LogInformation($"Profile updated for member {userId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile");
                TempData["ErrorMessage"] = "❌ Error updating profile. Please try again.";
            }

            return RedirectToAction("Profile");
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePassword(string NewPassword, string ConfirmPassword)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                // Validate passwords
                if (string.IsNullOrEmpty(NewPassword) || string.IsNullOrEmpty(ConfirmPassword))
                {
                    TempData["PasswordError"] = "❌ Please enter both password fields";
                    return RedirectToAction("Profile");
                }

                if (NewPassword != ConfirmPassword)
                {
                    TempData["PasswordError"] = "❌ Passwords do not match";
                    return RedirectToAction("Profile");
                }

                if (NewPassword.Length < 6)
                {
                    TempData["PasswordError"] = "❌ Password must be at least 6 characters long";
                    return RedirectToAction("Profile");
                }

                var userId = GetCurrentUserId();
                await _dataService.UpdatePasswordAsync(userId, NewPassword);

                TempData["PasswordSuccess"] = "✅ Password updated successfully!";
                _logger.LogInformation($"Password updated for member {userId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating password");
                TempData["PasswordError"] = "❌ Error updating password. Please try again.";
            }

            return RedirectToAction("Profile");
        }
    }
}
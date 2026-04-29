using Microsoft.AspNetCore.Mvc;
using GYM_ABD.Services;
using GYM_ABD.Models;

namespace GYM_ABD.Controllers
{
    public class TrainerController : Controller
    {
        private readonly ISupabaseService _dataService;
        private readonly ILogger<TrainerController> _logger;

        public TrainerController(ISupabaseService dataService, ILogger<TrainerController> logger)
        {
            _dataService = dataService;
            _logger = logger;
        }

        private bool CheckAuth()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "trainer";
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
                var dashboardData = await _dataService.GetTrainerDashboardDataAsync(userId);

                if (dashboardData == null)
                {
                    TempData["ErrorMessage"] = "Trainer profile not found";
                    return RedirectToAction("Logout", "Account");
                }

                return View(dashboardData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading trainer dashboard");
                TempData["ErrorMessage"] = "Error loading dashboard data";
                return View();
            }
        }

        public async Task<IActionResult> MyClasses()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var trainer = await _dataService.GetTrainerByUserIdAsync(userId);

                if (trainer == null)
                {
                    TempData["ErrorMessage"] = "Trainer profile not found";
                    return View(new List<GYM_ABD.Models.Class>());
                }

                var classes = await _dataService.GetClassesByTrainerIdAsync(trainer.Id);
                return View(classes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading classes");
                TempData["ErrorMessage"] = "Error loading classes";
                return View(new List<GYM_ABD.Models.Class>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> ClassDetails(Guid id)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var classModel = await _dataService.GetClassByIdAsync(id);

                if (classModel == null)
                {
                    TempData["ErrorMessage"] = "Class not found";
                    return RedirectToAction("MyClasses");
                }

                // Verify this trainer owns this class
                var userId = GetCurrentUserId();
                var trainer = await _dataService.GetTrainerByUserIdAsync(userId);

                if (trainer == null || classModel.TrainerId != trainer.Id)
                {
                    TempData["ErrorMessage"] = "You don't have access to this class";
                    return RedirectToAction("MyClasses");
                }

                return View(classModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading class details");
                TempData["ErrorMessage"] = "Error loading class details";
                return RedirectToAction("MyClasses");
            }
        }

        public async Task<IActionResult> MyMembers()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var trainer = await _dataService.GetTrainerByUserIdAsync(userId);

                if (trainer == null)
                {
                    TempData["ErrorMessage"] = "Trainer profile not found";
                    return View(new List<GYM_ABD.Models.Member>());
                }

                // Convert to List to match view's expected model type
                var membersList = trainer.AssignedMembers?.ToList() ?? new List<GYM_ABD.Models.Member>();
                return View(membersList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading members");
                TempData["ErrorMessage"] = "Error loading members";
                return View(new List<GYM_ABD.Models.Member>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> MemberDetails(Guid id)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var member = await _dataService.GetMemberByIdAsync(id);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member not found";
                    return RedirectToAction("MyMembers");
                }

                // Verify this trainer is assigned to this member
                var userId = GetCurrentUserId();
                var trainer = await _dataService.GetTrainerByUserIdAsync(userId);

                if (trainer == null || member.TrainerId != trainer.Id)
                {
                    TempData["ErrorMessage"] = "You don't have access to this member";
                    return RedirectToAction("MyMembers");
                }

                // Get member's attendance
                ViewBag.Attendance = await _dataService.GetAttendanceByMemberIdAsync(member.Id);
                return View(member);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading member details");
                TempData["ErrorMessage"] = "Error loading member details";
                return RedirectToAction("MyMembers");
            }
        }
        // Replace the MarkAttendance GET and POST methods in TrainerController.cs with these:

        [HttpGet]
        public async Task<IActionResult> MarkAttendance(Guid? classId = null)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var trainer = await _dataService.GetTrainerByUserIdAsync(userId);

                if (trainer == null)
                {
                    TempData["ErrorMessage"] = "Trainer profile not found";
                    return RedirectToAction("Dashboard");
                }

                var today = DateTime.Today;
                List<Member> availableMembers;

                if (classId.HasValue)
                {
                    // Get the class details
                    var selectedClass = await _dataService.GetClassByIdAsync(classId.Value);

                    if (selectedClass == null || selectedClass.TrainerId != trainer.Id)
                    {
                        TempData["ErrorMessage"] = "Class not found or you don't have access to it";
                        return RedirectToAction("MyClasses");
                    }

                    ViewBag.SelectedClass = selectedClass;

                    // Get enrolled members for this class
                    var enrollments = await _dataService.GetClassEnrollmentsAsync(classId.Value);
                    var enrolledMemberIds = enrollments.Select(e => e.MemberId).ToList();

                    // Get members who are enrolled in the class
                    var enrolledMembers = await _dataService.GetAllMembersAsync();
                    enrolledMembers = enrolledMembers.Where(m => enrolledMemberIds.Contains(m.Id)).ToList();

                    // Get members who have already been marked for attendance today for this class
                    var markedAttendances = await _dataService.GetTodayAttendanceAsync();
                    var alreadyMarkedMemberIds = markedAttendances
                        .Where(a => a.ClassId == classId.Value && a.Date.Date == today)
                        .Select(a => a.MemberId)
                        .ToList();

                    // Filter out members who have already been marked
                    availableMembers = enrolledMembers
                        .Where(m => !alreadyMarkedMemberIds.Contains(m.Id))
                        .ToList();
                }
                else
                {
                    // For general gym attendance, show all assigned members
                    availableMembers = trainer.AssignedMembers?.ToList() ?? new List<Member>();
                }

                ViewBag.Members = availableMembers;

                // Get today's classes for class selection
                var classes = await _dataService.GetClassesByTrainerIdAsync(trainer.Id);
                ViewBag.TodayClasses = classes.Where(c => c.ScheduleTime.Date == today).ToList();
                ViewBag.SelectedClassId = classId;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading mark attendance page");
                TempData["ErrorMessage"] = "Error loading page";
                return RedirectToAction("Dashboard");
            }
        }

        [HttpPost]
        public async Task<IActionResult> MarkAttendance(Guid memberId, Guid? classId)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var trainer = await _dataService.GetTrainerByUserIdAsync(userId);
                var member = await _dataService.GetMemberByIdAsync(memberId);

                if (trainer == null || member == null)
                {
                    TempData["ErrorMessage"] = "Invalid member or trainer";
                    return RedirectToAction("MarkAttendance", new { classId });
                }

                var today = DateTime.Today;

                // If marking for a specific class, verify enrollment and check for duplicate
                if (classId.HasValue)
                {
                    var classModel = await _dataService.GetClassByIdAsync(classId.Value);

                    if (classModel == null || classModel.TrainerId != trainer.Id)
                    {
                        TempData["ErrorMessage"] = "Invalid class selection";
                        return RedirectToAction("MarkAttendance", new { classId });
                    }

                    // Check if member is enrolled in this class
                    var enrollments = await _dataService.GetClassEnrollmentsAsync(classId.Value);
                    if (!enrollments.Any(e => e.MemberId == memberId))
                    {
                        TempData["ErrorMessage"] = "Member is not enrolled in this class";
                        return RedirectToAction("MarkAttendance", new { classId });
                    }

                    // Check if already marked for this class today
                    var existingAttendance = await _dataService.GetTodayAttendanceAsync();
                    if (existingAttendance.Any(a => a.MemberId == memberId && a.ClassId == classId.Value && a.Date.Date == today))
                    {
                        TempData["ErrorMessage"] = $"Attendance already marked for {member.FullName} in this class today";
                        return RedirectToAction("MarkAttendance", new { classId });
                    }
                }
                else
                {
                    // For general gym attendance, verify trainer assignment
                    if (member.TrainerId != trainer.Id)
                    {
                        TempData["ErrorMessage"] = "Invalid member selection";
                        return RedirectToAction("MarkAttendance");
                    }
                }

                var attendance = new Attendance
                {
                    MemberId = memberId,
                    ClassId = classId,
                    CheckInTime = DateTime.Now,
                    Date = today
                };

                await _dataService.CreateAttendanceAsync(attendance);

                if (classId.HasValue)
                {
                    var classModel = await _dataService.GetClassByIdAsync(classId.Value);
                    TempData["SuccessMessage"] = $"✅ Attendance marked for {member.FullName} in {classModel.Name}";
                }
                else
                {
                    TempData["SuccessMessage"] = $"✅ Attendance marked for {member.FullName}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking attendance");
                TempData["ErrorMessage"] = "Error marking attendance";
            }

            return RedirectToAction("MarkAttendance", new { classId });
        }
        [HttpGet]
        public async Task<IActionResult> Schedule()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var trainer = await _dataService.GetTrainerByUserIdAsync(userId);

                if (trainer == null)
                {
                    TempData["ErrorMessage"] = "Trainer profile not found";
                    return View(new List<GYM_ABD.Models.Class>());
                }

                var classes = await _dataService.GetClassesByTrainerIdAsync(trainer.Id);
                var upcomingClasses = classes.Where(c => c.ScheduleTime > DateTime.Now).OrderBy(c => c.ScheduleTime).ToList();

                return View(upcomingClasses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading schedule");
                TempData["ErrorMessage"] = "Error loading schedule";
                return View(new List<GYM_ABD.Models.Class>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var trainer = await _dataService.GetTrainerByUserIdAsync(userId);

                if (trainer == null)
                {
                    TempData["ErrorMessage"] = "Trainer profile not found";
                    return RedirectToAction("Logout", "Account");
                }

                // Get user email
                var user = await _dataService.GetUserByIdAsync(userId);
                ViewBag.Email = user?.Email;

                return View(trainer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading profile");
                TempData["ErrorMessage"] = "Error loading profile";
                return RedirectToAction("Dashboard");
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(Trainer model, string Email)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                model.UserId = userId;

                // Update trainer info
                await _dataService.UpdateTrainerAsync(model);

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
                _logger.LogInformation($"Profile updated for trainer {userId}");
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
                // Validate passwords match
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
                _logger.LogInformation($"Password updated for trainer {userId}");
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
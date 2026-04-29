using Microsoft.AspNetCore.Mvc;
using GYM_ABD.Models;
using GYM_ABD.Services;
using System.Text.Json;

namespace GYM_ABD.Controllers
{
    public class AdminController : Controller
    {
        private readonly ISupabaseService _dataService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(ISupabaseService dataService, ILogger<AdminController> logger)
        {
            _dataService = dataService;
            _logger = logger;
        }

        private bool CheckAuth()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "admin";
        }

        public async Task<IActionResult> Dashboard()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var dashboardData = await _dataService.GetAdminDashboardDataAsync();
                return View(dashboardData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin dashboard");
                TempData["ErrorMessage"] = "Error loading dashboard data";
                return View();
            }
        }

        // ========================================
        // MEMBERS MANAGEMENT
        // ========================================

        public async Task<IActionResult> Members()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var members = await _dataService.GetAllMembersAsync();
                return View(members);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading members");
                TempData["ErrorMessage"] = "Error loading members";
                return View(new List<Member>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditMember(Guid id)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var member = await _dataService.GetMemberByIdAsync(id);
                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member not found";
                    return RedirectToAction("Members");
                }

                ViewBag.Trainers = await _dataService.GetAllTrainersAsync();
                return View(member);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading member");
                return RedirectToAction("Members");
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditMember(Member model)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var existingMember = await _dataService.GetMemberByIdAsync(model.Id);
                if (existingMember == null)
                {
                    TempData["ErrorMessage"] = "Member not found";
                    return RedirectToAction("Members");
                }

                // Update member properties
                existingMember.FullName = model.FullName;
                existingMember.Phone = model.Phone;
                existingMember.Address = model.Address;
                existingMember.MembershipType = model.MembershipType;
                existingMember.MembershipStart = model.MembershipStart;
                existingMember.MembershipEnd = model.MembershipEnd;
                existingMember.IsActive = model.IsActive;
                existingMember.TrainerId = model.TrainerId;

                await _dataService.UpdateMemberAsync(existingMember);
                TempData["SuccessMessage"] = "✅ Member updated successfully!";
                return RedirectToAction("Members");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating member");
                TempData["ErrorMessage"] = "❌ Error updating member";
                ViewBag.Trainers = await _dataService.GetAllTrainersAsync();
                return View(model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> ToggleMemberStatus([FromBody] JsonElement data)
        {
            if (!CheckAuth())
                return Json(new { success = false, message = "Unauthorized" });

            try
            {
                var memberId = Guid.Parse(data.GetProperty("id").GetString());
                var member = await _dataService.GetMemberByIdAsync(memberId);

                if (member == null)
                    return Json(new { success = false, message = "Member not found" });

                member.IsActive = !member.IsActive;
                await _dataService.UpdateMemberAsync(member);

                return Json(new { success = true, message = "Status updated" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling member status");
                return Json(new { success = false, message = "Error occurred" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> AssignTrainer([FromBody] JsonElement data)
        {
            if (!CheckAuth())
                return Json(new { success = false, message = "Unauthorized" });

            try
            {
                var memberId = Guid.Parse(data.GetProperty("memberId").GetString());
                var trainerIdStr = data.GetProperty("trainerId").GetString();

                var member = await _dataService.GetMemberByIdAsync(memberId);
                if (member == null)
                    return Json(new { success = false, message = "Member not found" });

                member.TrainerId = string.IsNullOrEmpty(trainerIdStr) || trainerIdStr == "null"
                    ? null
                    : Guid.Parse(trainerIdStr);

                await _dataService.UpdateMemberAsync(member);
                return Json(new { success = true, message = "Trainer assigned successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning trainer");
                return Json(new { success = false, message = "Error occurred" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteMember(Guid id)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                await _dataService.DeleteMemberAsync(id);
                TempData["SuccessMessage"] = "✅ Member deleted successfully";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting member");
                TempData["ErrorMessage"] = "❌ Error deleting member";
            }

            return RedirectToAction("Members");
        }

        // ========================================
        // TRAINERS MANAGEMENT
        // ========================================

        public async Task<IActionResult> Trainers()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var trainers = await _dataService.GetAllTrainersAsync();
                return View(trainers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading trainers");
                TempData["ErrorMessage"] = "Error loading trainers";
                return View(new List<Trainer>());
            }
        }

        [HttpGet]
        public IActionResult CreateTrainer()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateTrainer(Trainer model)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                model.IsActive = true;
                model.CreatedAt = DateTime.UtcNow;
                await _dataService.CreateTrainerAsync(model);
                TempData["SuccessMessage"] = "✅ Trainer created successfully";
                return RedirectToAction("Trainers");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating trainer");
                TempData["ErrorMessage"] = "❌ Error creating trainer";
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditTrainer(Guid id)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var trainer = await _dataService.GetTrainerByIdAsync(id);
                if (trainer == null)
                {
                    TempData["ErrorMessage"] = "Trainer not found";
                    return RedirectToAction("Trainers");
                }
                return View(trainer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading trainer");
                return RedirectToAction("Trainers");
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditTrainer(Trainer model)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                await _dataService.UpdateTrainerAsync(model);
                TempData["SuccessMessage"] = "✅ Trainer updated successfully";
                return RedirectToAction("Trainers");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating trainer");
                TempData["ErrorMessage"] = "❌ Error updating trainer";
                return View(model);
            }
        }

        // ========================================
        // CLASSES MANAGEMENT
        // ========================================

        public async Task<IActionResult> Classes()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var classes = await _dataService.GetAllClassesAsync();
                return View(classes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading classes");
                TempData["ErrorMessage"] = "Error loading classes";
                return View(new List<Class>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> CreateClass()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Trainers = await _dataService.GetAllTrainersAsync();
                return View(new Class());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading trainers");
                TempData["ErrorMessage"] = "Error loading form";
                return RedirectToAction("Classes");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateClass(Class model)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                // Validate required fields
                if (string.IsNullOrEmpty(model.Name))
                {
                    TempData["ErrorMessage"] = "❌ Class name is required";
                    ViewBag.Trainers = await _dataService.GetAllTrainersAsync();
                    return View(model);
                }

                if (model.TrainerId == Guid.Empty)
                {
                    TempData["ErrorMessage"] = "❌ Please select a trainer";
                    ViewBag.Trainers = await _dataService.GetAllTrainersAsync();
                    return View(model);
                }

                if (model.ScheduleTime <= DateTime.Now)
                {
                    TempData["ErrorMessage"] = "❌ Schedule time must be in the future";
                    ViewBag.Trainers = await _dataService.GetAllTrainersAsync();
                    return View(model);
                }

                // Set defaults
                model.IsActive = true;
                model.CreatedAt = DateTime.UtcNow;

                if (model.DurationMinutes <= 0)
                    model.DurationMinutes = 60;

                if (model.Capacity <= 0)
                    model.Capacity = 20;

                await _dataService.CreateClassAsync(model);

                _logger.LogInformation($"Class created: {model.Name} at {model.ScheduleTime}");
                TempData["SuccessMessage"] = "✅ Class created successfully!";
                return RedirectToAction("Classes");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating class");
                TempData["ErrorMessage"] = $"❌ Error creating class: {ex.Message}";
                ViewBag.Trainers = await _dataService.GetAllTrainersAsync();
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditClass(Guid id)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var classModel = await _dataService.GetClassByIdAsync(id);
                if (classModel == null)
                {
                    TempData["ErrorMessage"] = "Class not found";
                    return RedirectToAction("Classes");
                }

                ViewBag.Trainers = await _dataService.GetAllTrainersAsync();
                return View(classModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading class");
                return RedirectToAction("Classes");
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditClass(Class model)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var existingClass = await _dataService.GetClassByIdAsync(model.Id);
                if (existingClass == null)
                {
                    TempData["ErrorMessage"] = "Class not found";
                    return RedirectToAction("Classes");
                }

                // Update properties
                existingClass.Name = model.Name;
                existingClass.Description = model.Description;
                existingClass.TrainerId = model.TrainerId;
                existingClass.ScheduleTime = model.ScheduleTime;
                existingClass.DurationMinutes = model.DurationMinutes;
                existingClass.Capacity = model.Capacity;
                existingClass.IsActive = model.IsActive;

                await _dataService.UpdateClassAsync(existingClass);
                TempData["SuccessMessage"] = "✅ Class updated successfully!";
                return RedirectToAction("Classes");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating class");
                TempData["ErrorMessage"] = "❌ Error updating class";
                ViewBag.Trainers = await _dataService.GetAllTrainersAsync();
                return View(model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteClass([FromBody] JsonElement data)
        {
            if (!CheckAuth())
                return Json(new { success = false, message = "Unauthorized" });

            try
            {
                var classId = Guid.Parse(data.GetProperty("id").GetString());
                var result = await _dataService.DeleteClassAsync(classId);

                if (result)
                {
                    _logger.LogInformation($"Class deleted: {classId}");
                    return Json(new { success = true, message = "Class deleted" });
                }

                return Json(new { success = false, message = "Class not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting class");
                return Json(new { success = false, message = "Error occurred" });
            }
        }

        // ========================================
        // PAYMENTS & REVENUE
        // ========================================

        public async Task<IActionResult> Payments()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var payments = await _dataService.GetAllPaymentsAsync();
                return View(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payments");
                TempData["ErrorMessage"] = "Error loading payments";
                return View(new List<Payment>());
            }
        }

        public async Task<IActionResult> Revenue()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var payments = await _dataService.GetAllPaymentsAsync();
                return View(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading revenue");
                TempData["ErrorMessage"] = "Error loading revenue";
                return View(new List<Payment>());
            }
        }

        // ========================================
        // ANALYTICS
        // ========================================

        public async Task<IActionResult> Analytics()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var dashboardData = await _dataService.GetAdminDashboardDataAsync();
                return View(dashboardData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading analytics");
                TempData["ErrorMessage"] = "Error loading analytics";
                return View();
            }
        }

        // ========================================
        // ATTENDANCE
        // ========================================

        public async Task<IActionResult> Attendance()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var attendance = await _dataService.GetTodayAttendanceAsync();
                return View(attendance);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading attendance");
                TempData["ErrorMessage"] = "Error loading attendance";
                return View(new List<Attendance>());
            }
        }

        // ========================================
        // API ENDPOINTS FOR AJAX
        // ========================================

        [HttpGet]
        public async Task<IActionResult> GetTrainersList()
        {
            if (!CheckAuth())
                return Json(new { success = false, message = "Unauthorized" });

            try
            {
                var trainers = await _dataService.GetAllTrainersAsync();
                var trainerList = trainers.Select(t => new
                {
                    id = t.Id.ToString(),
                    name = t.FullName,
                    specialization = t.Specialization
                }).ToList();

                return Json(new { success = true, data = trainerList });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting trainers list");
                return Json(new { success = false, message = "Error occurred" });
            }
        }
    }
}
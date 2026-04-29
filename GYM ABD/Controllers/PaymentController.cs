// Controllers/PaymentController.cs
using Microsoft.AspNetCore.Mvc;
using GYM_ABD.Models;
using GYM_ABD.Services;

namespace GYM_ABD.Controllers
{
    public class PaymentController : Controller
    {
        private readonly ISupabaseService _dataService;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(ISupabaseService dataService, ILogger<PaymentController> logger)
        {
            _dataService = dataService;
            _logger = logger;
        }

        private bool CheckAuth()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "admin" || role == "member";
        }

        private Guid GetCurrentUserId()
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            return Guid.Parse(userIdString);
        }

        // Admin: View all payments
        public async Task<IActionResult> Index()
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
                return View(new List<Payment>());
            }
        }

        // Member: Renew membership page
        [HttpGet]
        public async Task<IActionResult> RenewMembership()
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var member = await _dataService.GetMemberByUserIdAsync(userId);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found";
                    return RedirectToAction("Dashboard", "Member");
                }

                ViewBag.MemberInfo = member;
                ViewBag.MembershipPlans = MembershipPricing.Plans;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading renewal page");
                TempData["ErrorMessage"] = "Error loading page";
                return RedirectToAction("Dashboard", "Member");
            }
        }

        // Process payment
        [HttpPost]
        public async Task<IActionResult> ProcessPayment(string membershipType, int durationMonths, string paymentMethod)
        {
            if (!CheckAuth()) return RedirectToAction("Login", "Account");

            try
            {
                var userId = GetCurrentUserId();
                var member = await _dataService.GetMemberByUserIdAsync(userId);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found";
                    return RedirectToAction("RenewMembership");
                }

                // Calculate amount based on membership type and duration
                decimal amount = MembershipPricing.GetPrice(membershipType, durationMonths);

                if (amount == 0)
                {
                    TempData["ErrorMessage"] = "Invalid membership type";
                    return RedirectToAction("RenewMembership");
                }

                // Create payment record
                var payment = new Payment
                {
                    Id = Guid.NewGuid(),
                    MemberId = member.Id,
                    Amount = amount,
                    PaymentMethod = paymentMethod,
                    PaymentDate = DateTime.UtcNow,
                    Status = "paid", // In real app, this would be pending until payment gateway confirms
                    MembershipMonths = durationMonths,
                    Description = $"{membershipType} membership renewal - {durationMonths} month(s)",
                    CreatedAt = DateTime.UtcNow
                };

                await _dataService.CreatePaymentAsync(payment);

                // Update member's membership
                member.MembershipType = membershipType;

                // Extend membership from current end date or today (whichever is later)
                var startDate = member.MembershipEnd > DateTime.UtcNow ? member.MembershipEnd : DateTime.UtcNow;
                member.MembershipEnd = startDate.AddMonths(durationMonths);
                member.IsActive = true;

                await _dataService.UpdateMemberAsync(member);

                TempData["SuccessMessage"] = $"✅ Payment successful! Your {membershipType} membership has been activated for {durationMonths} month(s).";
                _logger.LogInformation($"Payment processed: Member {member.Id}, Amount ${amount}, Duration {durationMonths} months");

                return RedirectToAction("Payments", "Member");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing payment");
                TempData["ErrorMessage"] = "❌ Error processing payment. Please try again.";
                return RedirectToAction("RenewMembership");
            }
        }

        // Admin: Manual payment entry
        [HttpGet]
        public async Task<IActionResult> AddPayment()
        {
            var role = HttpContext.Session.GetString("Role");
            if (role != "admin") return RedirectToAction("Login", "Account");

            try
            {
                var members = await _dataService.GetAllMembersAsync();
                ViewBag.Members = members;
                ViewBag.MembershipPlans = MembershipPricing.Plans;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading add payment page");
                return RedirectToAction("Revenue", "Admin");
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddPayment(Guid memberId, string membershipType, int durationMonths, string paymentMethod)
        {
            var role = HttpContext.Session.GetString("Role");
            if (role != "admin") return RedirectToAction("Login", "Account");

            try
            {
                var member = await _dataService.GetMemberByIdAsync(memberId);
                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member not found";
                    return RedirectToAction("AddPayment");
                }

                decimal amount = MembershipPricing.GetPrice(membershipType, durationMonths);

                var payment = new Payment
                {
                    Id = Guid.NewGuid(),
                    MemberId = memberId,
                    Amount = amount,
                    PaymentMethod = paymentMethod,
                    PaymentDate = DateTime.UtcNow,
                    Status = "paid",
                    MembershipMonths = durationMonths,
                    Description = $"{membershipType} membership - {durationMonths} month(s) for {member.FullName}",
                    CreatedAt = DateTime.UtcNow
                };

                await _dataService.CreatePaymentAsync(payment);

                // Update member membership
                member.MembershipType = membershipType;
                var startDate = member.MembershipEnd > DateTime.UtcNow ? member.MembershipEnd : DateTime.UtcNow;
                member.MembershipEnd = startDate.AddMonths(durationMonths);
                member.IsActive = true;

                await _dataService.UpdateMemberAsync(member);

                TempData["SuccessMessage"] = "✅ Payment added successfully";
                return RedirectToAction("Revenue", "Admin");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding payment");
                TempData["ErrorMessage"] = "❌ Error adding payment";
                return RedirectToAction("AddPayment");
            }
        }
    }
}
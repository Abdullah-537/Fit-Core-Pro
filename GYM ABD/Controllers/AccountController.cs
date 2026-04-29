using Microsoft.AspNetCore.Mvc;
using GYM_ABD.Models.ViewModels;
using GYM_ABD.Services;

namespace GYM_ABD.Controllers
{
    public class AccountController : Controller
    {
        private readonly ISupabaseService _dataService;
        private readonly ILogger<AccountController> _logger;

        public AccountController(ISupabaseService dataService, ILogger<AccountController> logger)
        {
            _dataService = dataService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login()
        {
            // If already logged in, redirect to appropriate dashboard
            if (HttpContext.Session.GetString("UserId") != null)
            {
                var role = HttpContext.Session.GetString("Role");
                return RedirectToDashboard(role);
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var (success, userId, role) = await _dataService.LoginAsync(model.Email, model.Password);

                if (success)
                {
                    // Set session
                    HttpContext.Session.SetString("UserId", userId);
                    HttpContext.Session.SetString("Role", role);
                    HttpContext.Session.SetString("Email", model.Email);

                    TempData["SuccessMessage"] = "Login successful!";
                    return RedirectToDashboard(role);
                }

                ModelState.AddModelError("", "Invalid email or password");
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login");
                ModelState.AddModelError("", "An error occurred during login. Please try again.");
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            // Remove validation errors for fields not related to the selected role
            if (model.Role == "member")
            {
                // Remove Specialization validation errors since it's not needed for members
                ModelState.Remove("Specialization");
            }
            else if (model.Role == "trainer")
            {
                // Remove Address and DateOfBirth validation errors since they're not needed for trainers
                ModelState.Remove("Address");
                ModelState.Remove("DateOfBirth");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var (success, message) = await _dataService.RegisterAsync(model);

                if (success)
                {
                    TempData["SuccessMessage"] = "Registration successful! Please login.";
                    return RedirectToAction("Login");
                }

                ModelState.AddModelError("", message);
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration");
                ModelState.AddModelError("", "An error occurred during registration. Please try again.");
                return View(model);
            }
        }

        public async Task<IActionResult> Logout()
        {
            await _dataService.SignOutAsync();
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "You have been logged out successfully.";
            return RedirectToAction("Login");
        }

        private IActionResult RedirectToDashboard(string role)
        {
            return role?.ToLower() switch
            {
                "admin" => RedirectToAction("Dashboard", "Admin"),
                "trainer" => RedirectToAction("Dashboard", "Trainer"),
                "member" => RedirectToAction("Dashboard", "Member"),
                _ => RedirectToAction("Login")
            };
        }
    }
}
using Microsoft.AspNetCore.Mvc;
using PersonalExpenseTracker.Exceptions;
using PersonalExpenseTracker.Models.ViewModels;
using PersonalExpenseTracker.Services;

namespace PersonalExpenseTracker.Controllers
{
    /// <summary>
    /// Account Controller demonstrating:
    /// - Lab 4: Form Controls & Validation
    /// - Lab 5: Session & Cookies (Session Management, Cookie persistence)
    /// - Lab 6: ASP.NET MVC Architecture
    /// </summary>
    public class AccountController : Controller
    {
        private readonly IUserService _userService;

        public AccountController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (HttpContext.Session.GetInt32("UserId") != null)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = _userService.Authenticate(model.Email, model.Password);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid email address or password.");
                return View(model);
            }

            // Set Session state (Lab 5: Session Management)
            HttpContext.Session.SetInt32("UserId", user.UserId);
            HttpContext.Session.SetString("UserName", user.FullName);
            HttpContext.Session.SetString("UserEmail", user.Email);
            HttpContext.Session.SetString("EnrollmentNo", user.EnrollmentNo);
            HttpContext.Session.SetString("Currency", user.Currency);

            // Set Persistent Cookie if Remember Me is checked (Lab 5: Cookies)
            if (model.RememberMe)
            {
                var cookieOptions = new CookieOptions
                {
                    Expires = DateTime.UtcNow.AddDays(30),
                    HttpOnly = true,
                    IsEssential = true
                };
                Response.Cookies.Append("PET_UserEmail", user.Email, cookieOptions);
            }

            TempData["SuccessMessage"] = $"Welcome back, {user.FullName}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Dashboard");
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (HttpContext.Session.GetInt32("UserId") != null)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                int userId = _userService.RegisterUser(model);
                TempData["SuccessMessage"] = "Registration successful! You can now log in with your credentials.";
                return RedirectToAction(nameof(Login));
            }
            catch (ExpenseTrackerException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, "An unexpected error occurred during registration: " + ex.Message);
                return View(model);
            }
        }

        public IActionResult Logout()
        {
            // Clear Session & Cookies (Lab 5)
            HttpContext.Session.Clear();
            Response.Cookies.Delete("PET_UserEmail");
            TempData["SuccessMessage"] = "You have been logged out successfully.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult Profile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction(nameof(Login));

            var user = _userService.GetUserById(userId.Value);
            if (user == null) return RedirectToAction(nameof(Login));

            var vm = new ProfileViewModel
            {
                UserId = user.UserId,
                FullName = user.FullName,
                EnrollmentNo = user.EnrollmentNo,
                Email = user.Email,
                MobileNo = user.MobileNo,
                Currency = user.Currency,
                MonthlyBudgetLimit = user.MonthlyBudgetLimit
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Profile(ProfileViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction(nameof(Login));

            model.UserId = userId.Value;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                _userService.UpdateProfile(model);

                // Update session state
                HttpContext.Session.SetString("UserName", model.FullName);
                HttpContext.Session.SetString("Currency", model.Currency);

                // Optional password change
                if (!string.IsNullOrEmpty(model.NewPassword))
                {
                    if (string.IsNullOrEmpty(model.CurrentPassword))
                    {
                        ModelState.AddModelError("CurrentPassword", "Current password is required to change password.");
                        return View(model);
                    }
                    _userService.ChangePassword(userId.Value, model.CurrentPassword, model.NewPassword);
                }

                TempData["SuccessMessage"] = "Profile details updated successfully!";
                return RedirectToAction(nameof(Profile));
            }
            catch (ExpenseTrackerException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }
    }
}

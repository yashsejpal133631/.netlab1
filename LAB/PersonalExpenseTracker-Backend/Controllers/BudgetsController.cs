using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PersonalExpenseTracker.Models.ViewModels;
using PersonalExpenseTracker.Services;

namespace PersonalExpenseTracker.Controllers
{
    /// <summary>
    /// Budgets Controller demonstrating:
    /// - Lab 3: Expense Tracking with Alerts
    /// - Lab 6: MVC Controllers & ViewModels
    /// - Lab 7: MVC Layout, Partial Views & Validation
    /// </summary>
    public class BudgetsController : Controller
    {
        private readonly IBudgetService _budgetService;
        private readonly ICategoryService _categoryService;

        public BudgetsController(IBudgetService budgetService, ICategoryService categoryService)
        {
            _budgetService = budgetService;
            _categoryService = categoryService;
        }

        public IActionResult Index(int? month, int? year)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var targetMonth = month ?? DateTime.Today.Month;
            var targetYear = year ?? DateTime.Today.Year;

            var budgets = _budgetService.GetBudgetsForMonth(userId.Value, targetMonth, targetYear);
            var categories = _categoryService.GetCategoriesForUser(userId.Value, "Expense");

            ViewBag.SelectedMonth = targetMonth;
            ViewBag.SelectedYear = targetYear;
            ViewBag.CategoriesList = categories.Select(c => new SelectListItem
            {
                Value = c.CategoryId.ToString(),
                Text = c.Name
            }).ToList();

            ViewBag.Alerts = _budgetService.CheckBudgetAlerts(userId.Value, targetMonth, targetYear);

            return View(budgets);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetBudget(BudgetViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please provide valid budget details.";
                return RedirectToAction(nameof(Index), new { month = model.Month, year = model.Year });
            }

            try
            {
                _budgetService.SetOrUpdateBudget(userId.Value, model);
                TempData["SuccessMessage"] = "Budget set successfully!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error setting budget: " + ex.Message;
            }

            return RedirectToAction(nameof(Index), new { month = model.Month, year = model.Year });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id, int month, int year)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            try
            {
                _budgetService.DeleteBudget(id, userId.Value);
                TempData["SuccessMessage"] = "Budget removed successfully.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error deleting budget: " + ex.Message;
            }

            return RedirectToAction(nameof(Index), new { month, year });
        }
    }
}

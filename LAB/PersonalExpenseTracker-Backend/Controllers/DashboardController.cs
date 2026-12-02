using Microsoft.AspNetCore.Mvc;
using PersonalExpenseTracker.Models.ViewModels;
using PersonalExpenseTracker.Services;

namespace PersonalExpenseTracker.Controllers
{
    /// <summary>
    /// Dashboard Controller demonstrating:
    /// - Lab 6: ASP.NET MVC Architecture
    /// - Lab 9: Placement/Financial Dashboard using Data Controls & Charts
    /// - Lab 11: Feature Extension integrating MVC + Database + API
    /// </summary>
    public class DashboardController : Controller
    {
        private readonly IReportService _reportService;
        private readonly ITransactionService _transactionService;
        private readonly ICategoryService _categoryService;

        public DashboardController(IReportService reportService, ITransactionService transactionService, ICategoryService categoryService)
        {
            _reportService = reportService;
            _transactionService = transactionService;
            _categoryService = categoryService;
        }

        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var dashboardData = _reportService.GetDashboardData(userId.Value);
            return View(dashboardData);
        }
    }
}

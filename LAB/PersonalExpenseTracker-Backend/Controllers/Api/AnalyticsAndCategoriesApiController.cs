using Microsoft.AspNetCore.Mvc;
using PersonalExpenseTracker.Services;

namespace PersonalExpenseTracker.Controllers.Api
{
    [ApiController]
    [Route("api/analytics")]
    public class AnalyticsApiController : ControllerBase
    {
        private readonly IReportService _reportService;

        public AnalyticsApiController(IReportService reportService)
        {
            _reportService = reportService;
        }

        private int GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId") ?? 1;
        }

        [HttpGet("summary")]
        public IActionResult GetSummary()
        {
            int userId = GetCurrentUserId();
            var data = _reportService.GetDashboardData(userId);

            return Ok(new
            {
                success = true,
                user = new { data.CurrentUser.FullName, data.CurrentUser.Email, data.CurrentUser.Currency },
                totalBalance = data.TotalBalance,
                monthlyIncome = data.MonthlyIncome,
                monthlyExpense = data.MonthlyExpense,
                monthlySavings = data.MonthlySavings,
                savingsRate = data.SavingsRatePercentage,
                budgetLimit = data.MonthlyBudgetLimit,
                budgetSpentPercent = data.BudgetSpentPercentage,
                alerts = data.BudgetAlerts
            });
        }

        [HttpGet("charts")]
        public IActionResult GetChartData()
        {
            int userId = GetCurrentUserId();
            var data = _reportService.GetDashboardData(userId);

            return Ok(new
            {
                success = true,
                monthlyTrend = new
                {
                    labels = data.MonthlyLabels,
                    income = data.MonthlyIncomeData,
                    expense = data.MonthlyExpenseData
                },
                categoryBreakdown = new
                {
                    labels = data.CategoryLabels,
                    colors = data.CategoryColors,
                    data = data.CategoryExpenseData
                }
            });
        }
    }

    [ApiController]
    [Route("api/categories")]
    public class CategoriesApiController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesApiController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        private int GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId") ?? 1;
        }

        [HttpGet]
        public IActionResult GetAll([FromQuery] string? type)
        {
            int userId = GetCurrentUserId();
            var list = _categoryService.GetCategoriesForUser(userId, type);
            return Ok(new { success = true, count = list.Count, data = list });
        }
    }
}

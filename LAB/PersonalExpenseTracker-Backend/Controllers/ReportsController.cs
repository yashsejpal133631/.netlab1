using Microsoft.AspNetCore.Mvc;
using PersonalExpenseTracker.Services;
using System;

namespace PersonalExpenseTracker.Controllers
{
    /// <summary>
    /// Reports Controller demonstrating:
    /// - Lab 9: Placement Dashboard using Data Controls & Crystal Reports Style Statements
    /// - Lab 6: MVC Controllers & Custom Routing
    /// </summary>
    public class ReportsController : Controller
    {
        private readonly IReportService _reportService;

        public ReportsController(IReportService reportService)
        {
            _reportService = reportService;
        }

        public IActionResult Index(DateTime? startDate, DateTime? endDate)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var start = startDate ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var end = endDate ?? DateTime.Today;

            var report = _reportService.GenerateFinancialReport(userId.Value, start, end);
            return View(report);
        }

        /// <summary>
        /// Crystal-Report style printable financial statement.
        /// (Lab 9: Crystal Reports / Printable Statement)
        /// </summary>
        public IActionResult PrintReport(DateTime? startDate, DateTime? endDate)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var start = startDate ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var end = endDate ?? DateTime.Today;

            var report = _reportService.GenerateFinancialReport(userId.Value, start, end);
            return View(report);
        }

        /// <summary>
        /// Export transactions to CSV format for Excel.
        /// </summary>
        public IActionResult ExportCsv(DateTime? startDate, DateTime? endDate)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var bytes = _reportService.GenerateCsvExport(userId.Value, startDate, endDate);
            var fileName = $"Expense_Report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

            return File(bytes, "text/csv", fileName);
        }
    }
}

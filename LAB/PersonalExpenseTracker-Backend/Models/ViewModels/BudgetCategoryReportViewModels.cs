using Microsoft.AspNetCore.Mvc.Rendering;
using PersonalExpenseTracker.Models.Domain;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PersonalExpenseTracker.Models.ViewModels
{
    public class CategoryViewModel
    {
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Category Name is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 50 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Type { get; set; } = "Expense"; // Income or Expense

        [Required]
        public string Icon { get; set; } = "bi-tag";

        [Required]
        public string Color { get; set; } = "#4f46e5";

        [Range(0, 10000000, ErrorMessage = "Monthly budget limit must be a positive number.")]
        public decimal BudgetLimit { get; set; }
    }

    public class BudgetViewModel
    {
        public int BudgetId { get; set; }

        [Required(ErrorMessage = "Please select a category.")]
        public int CategoryId { get; set; }

        [Required]
        [Range(1, 12)]
        public int Month { get; set; } = DateTime.Today.Month;

        [Required]
        [Range(2020, 2030)]
        public int Year { get; set; } = DateTime.Today.Year;

        [Required(ErrorMessage = "Budget allocated amount is required.")]
        [Range(100, 10000000, ErrorMessage = "Allocated amount must be at least ₹100.")]
        public decimal AllocatedAmount { get; set; }

        [Range(50, 100)]
        public int AlertThresholdPercent { get; set; } = 80;

        public IEnumerable<SelectListItem> CategoriesList { get; set; } = new List<SelectListItem>();
    }

    /// <summary>
    /// Financial Statement and Report View Model.
    /// Demonstrates CO4 - Lab 9: Reports and Data Controls (Crystal-Report Style Output).
    /// </summary>
    public class FinancialReportViewModel
    {
        public User User { get; set; } = new();
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string ReportTitle { get; set; } = "Monthly Financial Statement";
        public DateTime GeneratedOn { get; set; } = DateTime.Now;

        // Financial Summary
        public decimal TotalIncome { get; set; }
        public decimal TotalExpense { get; set; }
        public decimal NetSavings => TotalIncome - TotalExpense;
        public decimal SavingsPercentage => TotalIncome > 0 ? Math.Round((NetSavings / TotalIncome) * 100m, 1) : 0;

        // Breakdown items
        public List<CategorySummaryItem> ExpenseByCategory { get; set; } = new();
        public List<CategorySummaryItem> IncomeByCategory { get; set; } = new();
        public List<Domain.Transaction> DetailedTransactions { get; set; } = new();
    }

    public class CategorySummaryItem
    {
        public string CategoryName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public decimal Percentage { get; set; }
        public int TransactionCount { get; set; }
    }
}

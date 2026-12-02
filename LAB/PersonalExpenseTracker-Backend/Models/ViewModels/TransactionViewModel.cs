using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PersonalExpenseTracker.Models.ViewModels
{
    /// <summary>
    /// Transaction View Model for Creating and Editing Transactions.
    /// Demonstrates CO2 - Lab 4: Form Controls & Validation.
    /// </summary>
    public class TransactionViewModel
    {
        public int TransactionId { get; set; }

        [Required(ErrorMessage = "Transaction Type is required (Income or Expense).")]
        [Display(Name = "Transaction Type")]
        public string Type { get; set; } = "Expense"; // Income or Expense

        [Required(ErrorMessage = "Please select an account / payment method.")]
        [Display(Name = "Account / Wallet")]
        public int AccountId { get; set; }

        [Required(ErrorMessage = "Please select a category.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Amount is required.")]
        [Range(0.01, 100000000.00, ErrorMessage = "Amount must be greater than zero.")]
        [DataType(DataType.Currency)]
        [Display(Name = "Amount (₹)")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Transaction Date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date")]
        public DateTime TransactionDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Description / Title is required.")]
        [StringLength(200, MinimumLength = 2, ErrorMessage = "Description must be between 2 and 200 characters.")]
        [Display(Name = "Description / Title")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Payment mode is required.")]
        [Display(Name = "Payment Mode")]
        public string PaymentMode { get; set; } = "UPI"; // UPI, NetBanking, Cash, Card

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
        [Display(Name = "Additional Notes (Optional)")]
        public string? Notes { get; set; }

        // Select lists for Dropdown rich controls (Lab 5 & 6)
        public IEnumerable<SelectListItem> AccountsList { get; set; } = new List<SelectListItem>();
        public IEnumerable<SelectListItem> CategoriesList { get; set; } = new List<SelectListItem>();
    }

    /// <summary>
    /// Filter model for transaction search and grid view.
    /// </summary>
    public class TransactionFilterViewModel
    {
        public string? SearchQuery { get; set; }
        public string? TypeFilter { get; set; } // All, Income, Expense
        public int? CategoryIdFilter { get; set; }
        public int? AccountIdFilter { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string SortBy { get; set; } = "date_desc";

        public IEnumerable<SelectListItem> CategoriesList { get; set; } = new List<SelectListItem>();
        public IEnumerable<SelectListItem> AccountsList { get; set; } = new List<SelectListItem>();
        public List<Domain.Transaction> Transactions { get; set; } = new();

        public decimal TotalFilteredIncome { get; set; }
        public decimal TotalFilteredExpense { get; set; }
        public decimal NetFilteredBalance => TotalFilteredIncome - TotalFilteredExpense;
    }
}

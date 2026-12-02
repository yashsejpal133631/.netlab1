using System;

namespace PersonalExpenseTracker.Models.Domain
{
    /// <summary>
    /// Budget Domain Model.
    /// Demonstrates CO1 - Lab 1: OOP Concepts (Class, Object, Constructor, Access Modifiers).
    /// </summary>
    public class Budget
    {
        public int BudgetId { get; set; }
        public int UserId { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string CategoryIcon { get; set; } = "bi-pie-chart";
        public string CategoryColor { get; set; } = "#4f46e5";
        public int Month { get; set; }
        public int Year { get; set; }
        public decimal AllocatedAmount { get; set; }
        public decimal SpentAmount { get; set; }
        public int AlertThresholdPercent { get; set; } = 80;

        public Budget() { }

        public decimal RemainingAmount => AllocatedAmount - SpentAmount;

        public decimal PercentageUsed => AllocatedAmount > 0 
            ? Math.Round((SpentAmount / AllocatedAmount) * 100m, 1) 
            : 0;

        public bool IsExceeded => SpentAmount > AllocatedAmount;
        public bool IsWarning => PercentageUsed >= AlertThresholdPercent && !IsExceeded;
    }
}

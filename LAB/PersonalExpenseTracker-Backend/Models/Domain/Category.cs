using System;

namespace PersonalExpenseTracker.Models.Domain
{
    /// <summary>
    /// Category Domain Model.
    /// Demonstrates CO1 - Lab 1: OOP Concepts (Class, Object, Constructor, Access Modifiers).
    /// </summary>
    public class Category
    {
        public int CategoryId { get; set; }
        public int? UserId { get; set; } // Null for system defaults
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = "Expense"; // "Income" or "Expense"
        public string Icon { get; set; } = "bi-tag";
        public string Color { get; set; } = "#4f46e5";
        public decimal BudgetLimit { get; set; }

        public Category() { }

        public Category(int categoryId, string name, string type, string icon, string color, decimal budgetLimit = 0, int? userId = null)
        {
            CategoryId = categoryId;
            Name = name;
            Type = type;
            Icon = icon;
            Color = color;
            BudgetLimit = budgetLimit;
            UserId = userId;
        }

        public bool IsIncome => string.Equals(Type, "Income", StringComparison.OrdinalIgnoreCase);
        public bool IsExpense => string.Equals(Type, "Expense", StringComparison.OrdinalIgnoreCase);
    }
}

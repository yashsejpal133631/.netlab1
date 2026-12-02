using PersonalExpenseTracker.Models.Domain;
using System.Collections.Generic;

namespace PersonalExpenseTracker.Models.ViewModels
{
    /// <summary>
    /// Dashboard View Model for displaying high-level financial health, summary cards, and charts.
    /// Demonstrates CO4 - Lab 9: Dashboard and Data Controls.
    /// </summary>
    public class DashboardViewModel
    {
        public User CurrentUser { get; set; } = new();

        // High level KPI metrics
        public decimal TotalBalance { get; set; }
        public decimal MonthlyIncome { get; set; }
        public decimal MonthlyExpense { get; set; }
        public decimal MonthlySavings => MonthlyIncome - MonthlyExpense;
        public decimal SavingsRatePercentage => MonthlyIncome > 0 
            ? Math.Round(((MonthlyIncome - MonthlyExpense) / MonthlyIncome) * 100m, 1) 
            : 0;

        public decimal MonthlyBudgetLimit { get; set; }
        public decimal BudgetSpentPercentage => MonthlyBudgetLimit > 0 
            ? Math.Round((MonthlyExpense / MonthlyBudgetLimit) * 100m, 1) 
            : 0;

        public int TotalTransactionsCount { get; set; }

        // Collections for display
        public List<Domain.Transaction> RecentTransactions { get; set; } = new();
        public List<Domain.Account> UserAccounts { get; set; } = new();
        public List<Domain.Budget> CategoryBudgets { get; set; } = new();

        // Chart Data (JSON-serializable)
        public List<string> MonthlyLabels { get; set; } = new();
        public List<decimal> MonthlyIncomeData { get; set; } = new();
        public List<decimal> MonthlyExpenseData { get; set; } = new();

        public List<string> CategoryLabels { get; set; } = new();
        public List<decimal> CategoryExpenseData { get; set; } = new();
        public List<string> CategoryColors { get; set; } = new();

        // Quick alerts
        public List<string> BudgetAlerts { get; set; } = new();
    }
}

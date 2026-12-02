using Microsoft.Data.SqlClient;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Models.Domain;
using PersonalExpenseTracker.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;

namespace PersonalExpenseTracker.Services
{
    public interface IReportService
    {
        DashboardViewModel GetDashboardData(int userId);
        FinancialReportViewModel GenerateFinancialReport(int userId, DateTime startDate, DateTime endDate);
        byte[] GenerateCsvExport(int userId, DateTime? startDate = null, DateTime? endDate = null);
    }

    /// <summary>
    /// Report Service implementing CO4 - Lab 9: Reports and Data Controls (Crystal-Report Style).
    /// </summary>
    public class ReportService : IReportService
    {
        private readonly DatabaseHelper _db;
        private readonly IUserService _userService;
        private readonly ITransactionService _transactionService;
        private readonly IBudgetService _budgetService;

        public ReportService(DatabaseHelper db, IUserService userService, ITransactionService transactionService, IBudgetService budgetService)
        {
            _db = db;
            _userService = userService;
            _transactionService = transactionService;
            _budgetService = budgetService;
        }

        public DashboardViewModel GetDashboardData(int userId)
        {
            var vm = new DashboardViewModel();
            var user = _userService.GetUserById(userId);
            if (user == null) return vm;

            vm.CurrentUser = user;
            vm.TotalBalance = _transactionService.GetTotalBalance(userId);
            vm.UserAccounts = _transactionService.GetUserAccounts(userId);
            vm.MonthlyBudgetLimit = user.MonthlyBudgetLimit;

            var now = DateTime.Today;
            var startOfMonth = new DateTime(now.Year, now.Month, 1);
            var endOfMonth = startOfMonth.AddMonths(1).AddTicks(-1);

            // Fetch this month's transactions
            var filter = new TransactionFilterViewModel
            {
                StartDate = startOfMonth,
                EndDate = endOfMonth
            };
            var monthTxs = _transactionService.GetUserTransactions(userId, filter);

            vm.MonthlyIncome = 0;
            vm.MonthlyExpense = 0;
            foreach (var tx in monthTxs)
            {
                if (tx.IsIncome) vm.MonthlyIncome += tx.Amount;
                else if (tx.IsExpense) vm.MonthlyExpense += tx.Amount;
            }

            // Recent 6 transactions
            var recentFilter = new TransactionFilterViewModel();
            var allTxs = _transactionService.GetUserTransactions(userId, recentFilter);
            vm.TotalTransactionsCount = allTxs.Count;
            vm.RecentTransactions = allTxs.Take(6).ToList();

            // Budgets for this month
            vm.CategoryBudgets = _budgetService.GetBudgetsForMonth(userId, now.Month, now.Year);
            vm.BudgetAlerts = _budgetService.CheckBudgetAlerts(userId, now.Month, now.Year);

            // 6 Months Monthly Trend for Bar Chart
            using var conn = _db.GetConnection();
            for (int i = 5; i >= 0; i--)
            {
                var targetMonth = now.AddMonths(-i);
                var monthStart = new DateTime(targetMonth.Year, targetMonth.Month, 1);
                var monthEnd = monthStart.AddMonths(1).AddTicks(-1);

                var trendSql = @"
                    SELECT 
                        ISNULL(SUM(CASE WHEN [Type] = 'Income' THEN [Amount] ELSE 0 END), 0) AS Income,
                        ISNULL(SUM(CASE WHEN [Type] = 'Expense' THEN [Amount] ELSE 0 END), 0) AS Expense
                    FROM [Transactions]
                    WHERE [UserId] = @UserId AND [TransactionDate] >= @Start AND [TransactionDate] <= @End";

                using var cmd = new SqlCommand(trendSql, conn);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@Start", monthStart);
                cmd.Parameters.AddWithValue("@End", monthEnd);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    vm.MonthlyLabels.Add(targetMonth.ToString("MMM yyyy"));
                    vm.MonthlyIncomeData.Add(reader.GetDecimal(0));
                    vm.MonthlyExpenseData.Add(reader.GetDecimal(1));
                }
            }

            // Category breakdown for Doughnut Chart (this month's expenses)
            var catBreakdownSql = @"
                SELECT c.[Name], c.[Color], ISNULL(SUM(t.[Amount]), 0) AS TotalAmount
                FROM [Transactions] t
                INNER JOIN [Categories] c ON t.[CategoryId] = c.[CategoryId]
                WHERE t.[UserId] = @UserId 
                  AND t.[Type] = 'Expense' 
                  AND t.[TransactionDate] >= @Start 
                  AND t.[TransactionDate] <= @End
                GROUP BY c.[Name], c.[Color]
                ORDER BY TotalAmount DESC";

            using (var catCmd = new SqlCommand(catBreakdownSql, conn))
            {
                catCmd.Parameters.AddWithValue("@UserId", userId);
                catCmd.Parameters.AddWithValue("@Start", startOfMonth);
                catCmd.Parameters.AddWithValue("@End", endOfMonth);

                using var reader = catCmd.ExecuteReader();
                while (reader.Read())
                {
                    vm.CategoryLabels.Add(reader.GetString(0));
                    vm.CategoryColors.Add(reader.GetString(1));
                    vm.CategoryExpenseData.Add(reader.GetDecimal(2));
                }
            }

            return vm;
        }

        public FinancialReportViewModel GenerateFinancialReport(int userId, DateTime startDate, DateTime endDate)
        {
            var user = _userService.GetUserById(userId) ?? new User();
            var report = new FinancialReportViewModel
            {
                User = user,
                StartDate = startDate.Date,
                EndDate = endDate.Date.AddDays(1).AddTicks(-1),
                GeneratedOn = DateTime.Now,
                ReportTitle = $"Financial Statement ({startDate:dd-MMM-yyyy} to {endDate:dd-MMM-yyyy})"
            };

            var filter = new TransactionFilterViewModel
            {
                StartDate = report.StartDate,
                EndDate = report.EndDate
            };

            report.DetailedTransactions = _transactionService.GetUserTransactions(userId, filter);

            foreach (var tx in report.DetailedTransactions)
            {
                if (tx.IsIncome) report.TotalIncome += tx.Amount;
                else if (tx.IsExpense) report.TotalExpense += tx.Amount;
            }

            // Category Breakdowns
            var expenseDict = new Dictionary<string, (decimal Total, int Count)>();
            var incomeDict = new Dictionary<string, (decimal Total, int Count)>();

            foreach (var tx in report.DetailedTransactions)
            {
                if (tx.IsExpense)
                {
                    if (!expenseDict.ContainsKey(tx.CategoryName))
                        expenseDict[tx.CategoryName] = (0, 0);
                    var current = expenseDict[tx.CategoryName];
                    expenseDict[tx.CategoryName] = (current.Total + tx.Amount, current.Count + 1);
                }
                else
                {
                    if (!incomeDict.ContainsKey(tx.CategoryName))
                        incomeDict[tx.CategoryName] = (0, 0);
                    var current = incomeDict[tx.CategoryName];
                    incomeDict[tx.CategoryName] = (current.Total + tx.Amount, current.Count + 1);
                }
            }

            foreach (var kv in expenseDict)
            {
                report.ExpenseByCategory.Add(new CategorySummaryItem
                {
                    CategoryName = kv.Key,
                    TotalAmount = kv.Value.Total,
                    TransactionCount = kv.Value.Count,
                    Percentage = report.TotalExpense > 0 ? Math.Round((kv.Value.Total / report.TotalExpense) * 100m, 1) : 0
                });
            }

            foreach (var kv in incomeDict)
            {
                report.IncomeByCategory.Add(new CategorySummaryItem
                {
                    CategoryName = kv.Key,
                    TotalAmount = kv.Value.Total,
                    TransactionCount = kv.Value.Count,
                    Percentage = report.TotalIncome > 0 ? Math.Round((kv.Value.Total / report.TotalIncome) * 100m, 1) : 0
                });
            }

            return report;
        }

        public byte[] GenerateCsvExport(int userId, DateTime? startDate = null, DateTime? endDate = null)
        {
            var filter = new TransactionFilterViewModel
            {
                StartDate = startDate,
                EndDate = endDate
            };
            var txs = _transactionService.GetUserTransactions(userId, filter);

            var sb = new StringBuilder();
            sb.AppendLine("Transaction ID,Date,Type,Category,Account,Payment Mode,Description,Notes,Amount (INR)");

            foreach (var tx in txs)
            {
                var cleanDesc = (tx.Description ?? "").Replace("\"", "\"\"");
                var cleanNotes = (tx.Notes ?? "").Replace("\"", "\"\"");
                sb.AppendLine($"{tx.TransactionId},{tx.TransactionDate:yyyy-MM-dd},{tx.Type},\"{tx.CategoryName}\",\"{tx.AccountName}\",{tx.PaymentMode},\"{cleanDesc}\",\"{cleanNotes}\",{tx.Amount.ToString("F2", CultureInfo.InvariantCulture)}");
            }

            return Encoding.UTF8.GetBytes(sb.ToString());
        }
    }
}

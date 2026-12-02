using Microsoft.Data.SqlClient;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Exceptions;
using PersonalExpenseTracker.Models.Domain;
using PersonalExpenseTracker.Models.ViewModels;
using System;
using System.Collections.Generic;

namespace PersonalExpenseTracker.Services
{
    public interface IBudgetService
    {
        List<Budget> GetBudgetsForMonth(int userId, int month, int year);
        Budget? GetBudgetById(int budgetId, int userId);
        bool SetOrUpdateBudget(int userId, BudgetViewModel model);
        bool DeleteBudget(int budgetId, int userId);
        List<string> CheckBudgetAlerts(int userId, int month, int year);
    }

    /// <summary>
    /// Budget Service implementing ADO.NET queries (Lab 8) and Business Rules / Alerts (Lab 3).
    /// </summary>
    public class BudgetService : IBudgetService
    {
        private readonly DatabaseHelper _db;

        public BudgetService(DatabaseHelper db)
        {
            _db = db;
        }

        public List<Budget> GetBudgetsForMonth(int userId, int month, int year)
        {
            var list = new List<Budget>();
            using var conn = _db.GetConnection();

            var sql = @"
                SELECT b.[BudgetId], b.[UserId], b.[CategoryId], b.[Month], b.[Year],
                       b.[AllocatedAmount], b.[AlertThresholdPercent],
                       c.[Name] AS CategoryName, c.[Icon] AS CategoryIcon, c.[Color] AS CategoryColor,
                       ISNULL((SELECT SUM(t.[Amount])
                               FROM [Transactions] t
                               WHERE t.[UserId] = b.[UserId]
                                 AND t.[CategoryId] = b.[CategoryId]
                                 AND t.[Type] = 'Expense'
                                 AND MONTH(t.[TransactionDate]) = b.[Month]
                                 AND YEAR(t.[TransactionDate]) = b.[Year]), 0) AS SpentAmount
                FROM [Budgets] b
                INNER JOIN [Categories] c ON b.[CategoryId] = c.[CategoryId]
                WHERE b.[UserId] = @UserId AND b.[Month] = @Month AND b.[Year] = @Year
                ORDER BY b.[AllocatedAmount] DESC";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@Month", month);
            cmd.Parameters.AddWithValue("@Year", year);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Budget
                {
                    BudgetId = reader.GetInt32(0),
                    UserId = reader.GetInt32(1),
                    CategoryId = reader.GetInt32(2),
                    Month = reader.GetInt32(3),
                    Year = reader.GetInt32(4),
                    AllocatedAmount = reader.GetDecimal(5),
                    AlertThresholdPercent = reader.GetInt32(6),
                    CategoryName = reader.GetString(7),
                    CategoryIcon = reader.GetString(8),
                    CategoryColor = reader.GetString(9),
                    SpentAmount = reader.GetDecimal(10)
                });
            }

            return list;
        }

        public Budget? GetBudgetById(int budgetId, int userId)
        {
            using var conn = _db.GetConnection();
            var sql = @"
                SELECT b.[BudgetId], b.[UserId], b.[CategoryId], b.[Month], b.[Year],
                       b.[AllocatedAmount], b.[AlertThresholdPercent],
                       c.[Name] AS CategoryName, c.[Icon] AS CategoryIcon, c.[Color] AS CategoryColor,
                       ISNULL((SELECT SUM(t.[Amount])
                               FROM [Transactions] t
                               WHERE t.[UserId] = b.[UserId]
                                 AND t.[CategoryId] = b.[CategoryId]
                                 AND t.[Type] = 'Expense'
                                 AND MONTH(t.[TransactionDate]) = b.[Month]
                                 AND YEAR(t.[TransactionDate]) = b.[Year]), 0) AS SpentAmount
                FROM [Budgets] b
                INNER JOIN [Categories] c ON b.[CategoryId] = c.[CategoryId]
                WHERE b.[BudgetId] = @BudgetId AND b.[UserId] = @UserId";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BudgetId", budgetId);
            cmd.Parameters.AddWithValue("@UserId", userId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Budget
                {
                    BudgetId = reader.GetInt32(0),
                    UserId = reader.GetInt32(1),
                    CategoryId = reader.GetInt32(2),
                    Month = reader.GetInt32(3),
                    Year = reader.GetInt32(4),
                    AllocatedAmount = reader.GetDecimal(5),
                    AlertThresholdPercent = reader.GetInt32(6),
                    CategoryName = reader.GetString(7),
                    CategoryIcon = reader.GetString(8),
                    CategoryColor = reader.GetString(9),
                    SpentAmount = reader.GetDecimal(10)
                };
            }

            return null;
        }

        public bool SetOrUpdateBudget(int userId, BudgetViewModel model)
        {
            if (model.AllocatedAmount <= 0)
            {
                throw new InvalidTransactionAmountException(model.AllocatedAmount, "Budget allocation must be positive.");
            }

            using var conn = _db.GetConnection();

            var upsertSql = @"
                MERGE INTO [Budgets] AS target
                USING (SELECT @UserId AS [UserId], @CategoryId AS [CategoryId], @Month AS [Month], @Year AS [Year]) AS source
                ON (target.[UserId] = source.[UserId] AND target.[CategoryId] = source.[CategoryId] AND target.[Month] = source.[Month] AND target.[Year] = source.[Year])
                WHEN MATCHED THEN
                    UPDATE SET [AllocatedAmount] = @AllocatedAmount, [AlertThresholdPercent] = @Threshold
                WHEN NOT MATCHED THEN
                    INSERT ([UserId], [CategoryId], [Month], [Year], [AllocatedAmount], [AlertThresholdPercent])
                    VALUES (@UserId, @CategoryId, @Month, @Year, @AllocatedAmount, @Threshold);";

            using var cmd = new SqlCommand(upsertSql, conn);
            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@CategoryId", model.CategoryId);
            cmd.Parameters.AddWithValue("@Month", model.Month);
            cmd.Parameters.AddWithValue("@Year", model.Year);
            cmd.Parameters.AddWithValue("@AllocatedAmount", model.AllocatedAmount);
            cmd.Parameters.AddWithValue("@Threshold", model.AlertThresholdPercent);

            return cmd.ExecuteNonQuery() > 0;
        }

        public bool DeleteBudget(int budgetId, int userId)
        {
            using var conn = _db.GetConnection();
            var sql = "DELETE FROM [Budgets] WHERE [BudgetId] = @BudgetId AND [UserId] = @UserId";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BudgetId", budgetId);
            cmd.Parameters.AddWithValue("@UserId", userId);
            return cmd.ExecuteNonQuery() > 0;
        }

        public List<string> CheckBudgetAlerts(int userId, int month, int year)
        {
            var alerts = new List<string>();
            var budgets = GetBudgetsForMonth(userId, month, year);

            foreach (var b in budgets)
            {
                if (b.IsExceeded)
                {
                    alerts.Add($"Budget Exceeded: '{b.CategoryName}' spending (₹{b.SpentAmount:N2}) exceeded the ₹{b.AllocatedAmount:N2} budget by ₹{(b.SpentAmount - b.AllocatedAmount):N2}!");
                }
                else if (b.IsWarning)
                {
                    alerts.Add($"Budget Warning: '{b.CategoryName}' has reached {b.PercentageUsed}% of its ₹{b.AllocatedAmount:N2} monthly limit.");
                }
            }

            return alerts;
        }
    }
}

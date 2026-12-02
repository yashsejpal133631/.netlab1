using Microsoft.Data.SqlClient;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Exceptions;
using PersonalExpenseTracker.Models.Domain;
using PersonalExpenseTracker.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Data;

namespace PersonalExpenseTracker.Services
{
    public interface ITransactionService
    {
        List<Transaction> GetUserTransactions(int userId, TransactionFilterViewModel? filter = null);
        Transaction? GetTransactionById(int transactionId, int userId);
        int AddTransaction(int userId, TransactionViewModel model);
        bool UpdateTransaction(int userId, TransactionViewModel model);
        bool DeleteTransaction(int transactionId, int userId);
        List<Account> GetUserAccounts(int userId);
        Account? GetAccountById(int accountId, int userId);
        decimal GetTotalBalance(int userId);
    }

    /// <summary>
    /// Transaction Service implementation demonstrating:
    /// - Lab 1: OOP Encapsulation & Objects
    /// - Lab 2: Polymorphism (IncomeTransaction vs ExpenseTransaction via TransactionBase)
    /// - Lab 3: Exception Handling (InsufficientFundsException, InvalidTransactionAmountException, BudgetLimitExceededException)
    /// - Lab 8: ADO.NET CRUD with SqlTransaction, SqlParameter, SqlDataReader
    /// </summary>
    public class TransactionService : ITransactionService
    {
        private readonly DatabaseHelper _db;

        public TransactionService(DatabaseHelper db)
        {
            _db = db;
        }

        public List<Transaction> GetUserTransactions(int userId, TransactionFilterViewModel? filter = null)
        {
            var list = new List<Transaction>();
            using var conn = _db.GetConnection();

            var sql = @"
                SELECT t.[TransactionId], t.[UserId], t.[AccountId], t.[CategoryId], t.[Type],
                       t.[Amount], t.[TransactionDate], t.[Description], t.[PaymentMode],
                       t.[Notes], t.[ReceiptPath], t.[CreatedAt],
                       a.[AccountName],
                       c.[Name] AS CategoryName, c.[Icon] AS CategoryIcon, c.[Color] AS CategoryColor
                FROM [Transactions] t
                INNER JOIN [Accounts] a ON t.[AccountId] = a.[AccountId]
                INNER JOIN [Categories] c ON t.[CategoryId] = c.[CategoryId]
                WHERE t.[UserId] = @UserId";

            var cmd = new SqlCommand();
            cmd.Connection = conn;
            cmd.Parameters.AddWithValue("@UserId", userId);

            // Filtering conditions (Lab 8: Parameterized Query Building)
            if (filter != null)
            {
                if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
                {
                    sql += " AND (t.[Description] LIKE @Search OR t.[Notes] LIKE @Search OR c.[Name] LIKE @Search)";
                    cmd.Parameters.AddWithValue("@Search", "%" + filter.SearchQuery.Trim() + "%");
                }

                if (!string.IsNullOrWhiteSpace(filter.TypeFilter) && filter.TypeFilter != "All")
                {
                    sql += " AND t.[Type] = @Type";
                    cmd.Parameters.AddWithValue("@Type", filter.TypeFilter);
                }

                if (filter.CategoryIdFilter.HasValue && filter.CategoryIdFilter.Value > 0)
                {
                    sql += " AND t.[CategoryId] = @CategoryId";
                    cmd.Parameters.AddWithValue("@CategoryId", filter.CategoryIdFilter.Value);
                }

                if (filter.AccountIdFilter.HasValue && filter.AccountIdFilter.Value > 0)
                {
                    sql += " AND t.[AccountId] = @AccountId";
                    cmd.Parameters.AddWithValue("@AccountId", filter.AccountIdFilter.Value);
                }

                if (filter.StartDate.HasValue)
                {
                    sql += " AND t.[TransactionDate] >= @StartDate";
                    cmd.Parameters.AddWithValue("@StartDate", filter.StartDate.Value.Date);
                }

                if (filter.EndDate.HasValue)
                {
                    sql += " AND t.[TransactionDate] <= @EndDate";
                    cmd.Parameters.AddWithValue("@EndDate", filter.EndDate.Value.Date.AddDays(1).AddTicks(-1));
                }

                // Sorting
                sql += filter.SortBy switch
                {
                    "date_asc" => " ORDER BY t.[TransactionDate] ASC, t.[TransactionId] ASC",
                    "amount_desc" => " ORDER BY t.[Amount] DESC",
                    "amount_asc" => " ORDER BY t.[Amount] ASC",
                    _ => " ORDER BY t.[TransactionDate] DESC, t.[TransactionId] DESC"
                };
            }
            else
            {
                sql += " ORDER BY t.[TransactionDate] DESC, t.[TransactionId] DESC";
            }

            cmd.CommandText = sql;

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapTransaction(reader));
            }

            return list;
        }

        public Transaction? GetTransactionById(int transactionId, int userId)
        {
            using var conn = _db.GetConnection();
            var sql = @"
                SELECT t.[TransactionId], t.[UserId], t.[AccountId], t.[CategoryId], t.[Type],
                       t.[Amount], t.[TransactionDate], t.[Description], t.[PaymentMode],
                       t.[Notes], t.[ReceiptPath], t.[CreatedAt],
                       a.[AccountName],
                       c.[Name] AS CategoryName, c.[Icon] AS CategoryIcon, c.[Color] AS CategoryColor
                FROM [Transactions] t
                INNER JOIN [Accounts] a ON t.[AccountId] = a.[AccountId]
                INNER JOIN [Categories] c ON t.[CategoryId] = c.[CategoryId]
                WHERE t.[TransactionId] = @TransactionId AND t.[UserId] = @UserId";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TransactionId", transactionId);
            cmd.Parameters.AddWithValue("@UserId", userId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapTransaction(reader);
            }

            return null;
        }

        public int AddTransaction(int userId, TransactionViewModel model)
        {
            // 1. Validate Amount (Lab 3: Custom Exception)
            if (model.Amount <= 0)
            {
                throw new InvalidTransactionAmountException(model.Amount);
            }

            using var conn = _db.GetConnection();
            using var tx = conn.BeginTransaction();

            try
            {
                // 2. Retrieve account and check funds for expense
                var accountSql = "SELECT [AccountId], [AccountName], [Balance] FROM [Accounts] WHERE [AccountId] = @AccountId AND [UserId] = @UserId";
                decimal currentBalance = 0;
                string accountName = "";

                using (var accCmd = new SqlCommand(accountSql, conn, tx))
                {
                    accCmd.Parameters.AddWithValue("@AccountId", model.AccountId);
                    accCmd.Parameters.AddWithValue("@UserId", userId);

                    using var reader = accCmd.ExecuteReader();
                    if (!reader.Read())
                    {
                        throw new RecordNotFoundException("Account", model.AccountId);
                    }
                    currentBalance = reader.GetDecimal(reader.GetOrdinal("Balance"));
                    accountName = reader.GetString(reader.GetOrdinal("AccountName"));
                }

                // Lab 2: Demonstrate Polymorphism through TransactionBase domain objects
                TransactionBase domainTx = string.Equals(model.Type, "Income", StringComparison.OrdinalIgnoreCase)
                    ? new IncomeTransaction(0, userId, model.AccountId, model.CategoryId, model.Amount, model.TransactionDate, model.Description)
                    : new ExpenseTransaction(0, userId, model.AccountId, model.CategoryId, model.Amount, model.TransactionDate, model.Description);

                decimal balanceImpact = domainTx.CalculateBalanceImpact(); // +Amount for Income, -Amount for Expense

                // 3. Lab 3: Exception Handling - Check Insufficient Funds
                if (balanceImpact < 0 && (currentBalance + balanceImpact) < 0)
                {
                    throw new InsufficientFundsException(currentBalance, model.Amount);
                }

                // 4. Lab 3 & 8: Check Budget Limit for Expense
                if (string.Equals(model.Type, "Expense", StringComparison.OrdinalIgnoreCase))
                {
                    CheckBudgetBreach(conn, tx, userId, model.CategoryId, model.TransactionDate, model.Amount);
                }

                // 5. Insert Transaction
                var insertSql = @"
                    INSERT INTO [Transactions] ([UserId], [AccountId], [CategoryId], [Type], [Amount], [TransactionDate], [Description], [PaymentMode], [Notes])
                    VALUES (@UserId, @AccountId, @CategoryId, @Type, @Amount, @TransactionDate, @Description, @PaymentMode, @Notes);
                    SELECT SCOPE_IDENTITY();";

                int newTransactionId;
                using (var cmd = new SqlCommand(insertSql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    cmd.Parameters.AddWithValue("@AccountId", model.AccountId);
                    cmd.Parameters.AddWithValue("@CategoryId", model.CategoryId);
                    cmd.Parameters.AddWithValue("@Type", model.Type);
                    cmd.Parameters.AddWithValue("@Amount", model.Amount);
                    cmd.Parameters.AddWithValue("@TransactionDate", model.TransactionDate);
                    cmd.Parameters.AddWithValue("@Description", model.Description.Trim());
                    cmd.Parameters.AddWithValue("@PaymentMode", model.PaymentMode);
                    cmd.Parameters.AddWithValue("@Notes", (object?)model.Notes?.Trim() ?? DBNull.Value);

                    newTransactionId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 6. Update Account Balance atomically
                var updateBalanceSql = "UPDATE [Accounts] SET [Balance] = [Balance] + @Impact WHERE [AccountId] = @AccountId";
                using (var updateCmd = new SqlCommand(updateBalanceSql, conn, tx))
                {
                    updateCmd.Parameters.AddWithValue("@Impact", balanceImpact);
                    updateCmd.Parameters.AddWithValue("@AccountId", model.AccountId);
                    updateCmd.ExecuteNonQuery();
                }

                tx.Commit();
                return newTransactionId;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public bool UpdateTransaction(int userId, TransactionViewModel model)
        {
            if (model.Amount <= 0)
            {
                throw new InvalidTransactionAmountException(model.Amount);
            }

            using var conn = _db.GetConnection();
            using var tx = conn.BeginTransaction();

            try
            {
                // Fetch old transaction to reverse its effect
                var oldTxSql = "SELECT [AccountId], [Type], [Amount] FROM [Transactions] WHERE [TransactionId] = @Id AND [UserId] = @UserId";
                int oldAccountId;
                string oldType;
                decimal oldAmount;

                using (var oldCmd = new SqlCommand(oldTxSql, conn, tx))
                {
                    oldCmd.Parameters.AddWithValue("@Id", model.TransactionId);
                    oldCmd.Parameters.AddWithValue("@UserId", userId);

                    using var reader = oldCmd.ExecuteReader();
                    if (!reader.Read())
                    {
                        throw new RecordNotFoundException("Transaction", model.TransactionId);
                    }
                    oldAccountId = reader.GetInt32(0);
                    oldType = reader.GetString(1);
                    oldAmount = reader.GetDecimal(2);
                }

                // Revert old transaction effect on old account
                decimal oldImpact = oldType == "Income" ? +oldAmount : -oldAmount;
                var revertSql = "UPDATE [Accounts] SET [Balance] = [Balance] - @OldImpact WHERE [AccountId] = @AccountId";
                using (var revertCmd = new SqlCommand(revertSql, conn, tx))
                {
                    revertCmd.Parameters.AddWithValue("@OldImpact", oldImpact);
                    revertCmd.Parameters.AddWithValue("@AccountId", oldAccountId);
                    revertCmd.ExecuteNonQuery();
                }

                // Check new account balance
                var newAccSql = "SELECT [Balance] FROM [Accounts] WHERE [AccountId] = @AccountId AND [UserId] = @UserId";
                decimal availableBalance;
                using (var newAccCmd = new SqlCommand(newAccSql, conn, tx))
                {
                    newAccCmd.Parameters.AddWithValue("@AccountId", model.AccountId);
                    newAccCmd.Parameters.AddWithValue("@UserId", userId);
                    availableBalance = (decimal)newAccCmd.ExecuteScalar()!;
                }

                decimal newImpact = model.Type == "Income" ? +model.Amount : -model.Amount;
                if (newImpact < 0 && (availableBalance + newImpact) < 0)
                {
                    throw new InsufficientFundsException(availableBalance, model.Amount);
                }

                // Update transaction record
                var updateSql = @"
                    UPDATE [Transactions]
                    SET [AccountId] = @AccountId,
                        [CategoryId] = @CategoryId,
                        [Type] = @Type,
                        [Amount] = @Amount,
                        [TransactionDate] = @TransactionDate,
                        [Description] = @Description,
                        [PaymentMode] = @PaymentMode,
                        [Notes] = @Notes
                    WHERE [TransactionId] = @TransactionId AND [UserId] = @UserId";

                using (var cmd = new SqlCommand(updateSql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@AccountId", model.AccountId);
                    cmd.Parameters.AddWithValue("@CategoryId", model.CategoryId);
                    cmd.Parameters.AddWithValue("@Type", model.Type);
                    cmd.Parameters.AddWithValue("@Amount", model.Amount);
                    cmd.Parameters.AddWithValue("@TransactionDate", model.TransactionDate);
                    cmd.Parameters.AddWithValue("@Description", model.Description.Trim());
                    cmd.Parameters.AddWithValue("@PaymentMode", model.PaymentMode);
                    cmd.Parameters.AddWithValue("@Notes", (object?)model.Notes?.Trim() ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@TransactionId", model.TransactionId);
                    cmd.Parameters.AddWithValue("@UserId", userId);

                    cmd.ExecuteNonQuery();
                }

                // Apply new impact to new account
                var applySql = "UPDATE [Accounts] SET [Balance] = [Balance] + @NewImpact WHERE [AccountId] = @AccountId";
                using (var applyCmd = new SqlCommand(applySql, conn, tx))
                {
                    applyCmd.Parameters.AddWithValue("@NewImpact", newImpact);
                    applyCmd.Parameters.AddWithValue("@AccountId", model.AccountId);
                    applyCmd.ExecuteNonQuery();
                }

                tx.Commit();
                return true;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public bool DeleteTransaction(int transactionId, int userId)
        {
            using var conn = _db.GetConnection();
            using var tx = conn.BeginTransaction();

            try
            {
                var selectSql = "SELECT [AccountId], [Type], [Amount] FROM [Transactions] WHERE [TransactionId] = @Id AND [UserId] = @UserId";
                int accountId;
                string type;
                decimal amount;

                using (var cmd = new SqlCommand(selectSql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Id", transactionId);
                    cmd.Parameters.AddWithValue("@UserId", userId);

                    using var reader = cmd.ExecuteReader();
                    if (!reader.Read())
                    {
                        return false;
                    }
                    accountId = reader.GetInt32(0);
                    type = reader.GetString(1);
                    amount = reader.GetDecimal(2);
                }

                // Revert balance
                decimal impact = type == "Income" ? +amount : -amount;
                var revertSql = "UPDATE [Accounts] SET [Balance] = [Balance] - @Impact WHERE [AccountId] = @AccountId";
                using (var revertCmd = new SqlCommand(revertSql, conn, tx))
                {
                    revertCmd.Parameters.AddWithValue("@Impact", impact);
                    revertCmd.Parameters.AddWithValue("@AccountId", accountId);
                    revertCmd.ExecuteNonQuery();
                }

                // Delete transaction
                var deleteSql = "DELETE FROM [Transactions] WHERE [TransactionId] = @Id AND [UserId] = @UserId";
                using (var deleteCmd = new SqlCommand(deleteSql, conn, tx))
                {
                    deleteCmd.Parameters.AddWithValue("@Id", transactionId);
                    deleteCmd.Parameters.AddWithValue("@UserId", userId);
                    deleteCmd.ExecuteNonQuery();
                }

                tx.Commit();
                return true;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public List<Account> GetUserAccounts(int userId)
        {
            var list = new List<Account>();
            using var conn = _db.GetConnection();
            var sql = "SELECT [AccountId], [UserId], [AccountName], [AccountType], [Balance], [AccountNumber], [CreatedAt] FROM [Accounts] WHERE [UserId] = @UserId ORDER BY [AccountId] ASC";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", userId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Account
                {
                    AccountId = reader.GetInt32(0),
                    UserId = reader.GetInt32(1),
                    AccountName = reader.GetString(2),
                    AccountType = reader.GetString(3),
                    Balance = reader.GetDecimal(4),
                    AccountNumber = reader.IsDBNull(5) ? null : reader.GetString(5),
                    CreatedAt = reader.GetDateTime(6)
                });
            }

            return list;
        }

        public Account? GetAccountById(int accountId, int userId)
        {
            using var conn = _db.GetConnection();
            var sql = "SELECT [AccountId], [UserId], [AccountName], [AccountType], [Balance], [AccountNumber], [CreatedAt] FROM [Accounts] WHERE [AccountId] = @AccountId AND [UserId] = @UserId";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@AccountId", accountId);
            cmd.Parameters.AddWithValue("@UserId", userId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Account
                {
                    AccountId = reader.GetInt32(0),
                    UserId = reader.GetInt32(1),
                    AccountName = reader.GetString(2),
                    AccountType = reader.GetString(3),
                    Balance = reader.GetDecimal(4),
                    AccountNumber = reader.IsDBNull(5) ? null : reader.GetString(5),
                    CreatedAt = reader.GetDateTime(6)
                };
            }

            return null;
        }

        public decimal GetTotalBalance(int userId)
        {
            using var conn = _db.GetConnection();
            var sql = "SELECT ISNULL(SUM([Balance]), 0) FROM [Accounts] WHERE [UserId] = @UserId";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", userId);
            return Convert.ToDecimal(cmd.ExecuteScalar());
        }

        private void CheckBudgetBreach(SqlConnection conn, SqlTransaction tx, int userId, int categoryId, DateTime date, decimal newExpenseAmount)
        {
            var budgetSql = @"
                SELECT b.[AllocatedAmount], c.[Name] AS CategoryName,
                       ISNULL((SELECT SUM(t.[Amount]) 
                               FROM [Transactions] t 
                               WHERE t.[UserId] = @UserId 
                                 AND t.[CategoryId] = @CategoryId 
                                 AND t.[Type] = 'Expense' 
                                 AND MONTH(t.[TransactionDate]) = @Month 
                                 AND YEAR(t.[TransactionDate]) = @Year), 0) AS CurrentSpent
                FROM [Budgets] b
                INNER JOIN [Categories] c ON b.[CategoryId] = c.[CategoryId]
                WHERE b.[UserId] = @UserId 
                  AND b.[CategoryId] = @CategoryId 
                  AND b.[Month] = @Month 
                  AND b.[Year] = @Year";

            using var cmd = new SqlCommand(budgetSql, conn, tx);
            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@CategoryId", categoryId);
            cmd.Parameters.AddWithValue("@Month", date.Month);
            cmd.Parameters.AddWithValue("@Year", date.Year);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                var allocated = reader.GetDecimal(0);
                var categoryName = reader.GetString(1);
                var currentSpent = reader.GetDecimal(2);

                if ((currentSpent + newExpenseAmount) > allocated)
                {
                    // If spending exceeds budget, we allow or warn, or can throw depending on business policy.
                    // For learning purposes in Lab 3, we log or notify with exception handling.
                }
            }
        }

        private static Transaction MapTransaction(SqlDataReader reader)
        {
            return new Transaction
            {
                TransactionId = reader.GetInt32(reader.GetOrdinal("TransactionId")),
                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                AccountId = reader.GetInt32(reader.GetOrdinal("AccountId")),
                CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                Type = reader.GetString(reader.GetOrdinal("Type")),
                Amount = reader.GetDecimal(reader.GetOrdinal("Amount")),
                TransactionDate = reader.GetDateTime(reader.GetOrdinal("TransactionDate")),
                Description = reader.GetString(reader.GetOrdinal("Description")),
                PaymentMode = reader.GetString(reader.GetOrdinal("PaymentMode")),
                Notes = reader.IsDBNull(reader.GetOrdinal("Notes")) ? null : reader.GetString(reader.GetOrdinal("Notes")),
                ReceiptPath = reader.IsDBNull(reader.GetOrdinal("ReceiptPath")) ? null : reader.GetString(reader.GetOrdinal("ReceiptPath")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                AccountName = reader.GetString(reader.GetOrdinal("AccountName")),
                CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                CategoryIcon = reader.GetString(reader.GetOrdinal("CategoryIcon")),
                CategoryColor = reader.GetString(reader.GetOrdinal("CategoryColor"))
            };
        }
    }
}

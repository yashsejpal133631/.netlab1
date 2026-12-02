using Microsoft.Data.SqlClient;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Exceptions;
using PersonalExpenseTracker.Models.Domain;
using PersonalExpenseTracker.Models.ViewModels;
using System;
using System.Data;

namespace PersonalExpenseTracker.Services
{
    /// <summary>
    /// User Service Interface demonstrating CO1 - Lab 2: Interface design.
    /// </summary>
    public interface IUserService
    {
        User? Authenticate(string email, string password);
        User? GetUserById(int userId);
        User? GetUserByEmail(string email);
        int RegisterUser(RegisterViewModel model);
        bool UpdateProfile(ProfileViewModel model);
        bool ChangePassword(int userId, string currentPassword, string newPassword);
    }

    /// <summary>
    /// User Service Implementation using ADO.NET (Lab 8).
    /// </summary>
    public class UserService : IUserService
    {
        private readonly DatabaseHelper _db;

        public UserService(DatabaseHelper db)
        {
            _db = db;
        }

        public User? Authenticate(string email, string password)
        {
            using var conn = _db.GetConnection();
            var sql = @"SELECT [UserId], [FullName], [EnrollmentNo], [Email], [PasswordHash], [MobileNo], [Currency], [MonthlyBudgetLimit], [CreatedAt]
                        FROM [Users]
                        WHERE [Email] = @Email";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Email", email.Trim().ToLowerInvariant());

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                var storedHash = reader.GetString(reader.GetOrdinal("PasswordHash"));
                var inputHash = DatabaseHelper.HashPassword(password);

                if (string.Equals(storedHash, inputHash, StringComparison.OrdinalIgnoreCase))
                {
                    return MapUserFromReader(reader);
                }
            }

            return null;
        }

        public User? GetUserById(int userId)
        {
            using var conn = _db.GetConnection();
            var sql = @"SELECT [UserId], [FullName], [EnrollmentNo], [Email], [PasswordHash], [MobileNo], [Currency], [MonthlyBudgetLimit], [CreatedAt]
                        FROM [Users]
                        WHERE [UserId] = @UserId";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", userId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapUserFromReader(reader);
            }

            return null;
        }

        public User? GetUserByEmail(string email)
        {
            using var conn = _db.GetConnection();
            var sql = @"SELECT [UserId], [FullName], [EnrollmentNo], [Email], [PasswordHash], [MobileNo], [Currency], [MonthlyBudgetLimit], [CreatedAt]
                        FROM [Users]
                        WHERE [Email] = @Email";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Email", email.Trim().ToLowerInvariant());

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapUserFromReader(reader);
            }

            return null;
        }

        public int RegisterUser(RegisterViewModel model)
        {
            using var conn = _db.GetConnection();

            // Check if email already exists
            var checkSql = "SELECT COUNT(*) FROM [Users] WHERE [Email] = @Email";
            using (var checkCmd = new SqlCommand(checkSql, conn))
            {
                checkCmd.Parameters.AddWithValue("@Email", model.Email.Trim().ToLowerInvariant());
                int count = (int)checkCmd.ExecuteScalar()!;
                if (count > 0)
                {
                    throw new ExpenseTrackerException($"An account with email '{model.Email}' is already registered.", "EXP_ERR_USER_EXISTS");
                }
            }

            // Begin ADO.NET Transaction (Lab 8: SqlTransaction)
            using var transaction = conn.BeginTransaction();
            try
            {
                var insertUserSql = @"
                    INSERT INTO [Users] ([FullName], [EnrollmentNo], [Email], [PasswordHash], [MobileNo], [Currency], [MonthlyBudgetLimit], [CreatedAt])
                    VALUES (@FullName, @EnrollmentNo, @Email, @PasswordHash, @MobileNo, @Currency, @MonthlyBudgetLimit);
                    SELECT SCOPE_IDENTITY();";

                int userId;
                using (var cmd = new SqlCommand(insertUserSql, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@FullName", model.FullName.Trim());
                    cmd.Parameters.AddWithValue("@EnrollmentNo", model.EnrollmentNo.Trim());
                    cmd.Parameters.AddWithValue("@Email", model.Email.Trim().ToLowerInvariant());
                    cmd.Parameters.AddWithValue("@PasswordHash", DatabaseHelper.HashPassword(model.Password));
                    cmd.Parameters.AddWithValue("@MobileNo", (object?)model.MobileNo?.Trim() ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Currency", model.Currency);
                    cmd.Parameters.AddWithValue("@MonthlyBudgetLimit", model.MonthlyBudgetLimit);

                    userId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // Create initial default accounts for new user
                var insertAccSql = @"
                    INSERT INTO [Accounts] ([UserId], [AccountName], [AccountType], [Balance], [AccountNumber]) VALUES
                    (@UserId, 'Cash on Hand', 'Cash', 1000.00, NULL),
                    (@UserId, 'Primary Bank Account', 'Bank', 10000.00, 'ACC-' + CAST(@UserId AS NVARCHAR(10))),
                    (@UserId, 'UPI / Wallet', 'UPI', 2000.00, 'user' + CAST(@UserId AS NVARCHAR(10)) + '@upi');";

                using (var accCmd = new SqlCommand(insertAccSql, conn, transaction))
                {
                    accCmd.Parameters.AddWithValue("@UserId", userId);
                    accCmd.ExecuteNonQuery();
                }

                transaction.Commit();
                return userId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public bool UpdateProfile(ProfileViewModel model)
        {
            using var conn = _db.GetConnection();
            var sql = @"UPDATE [Users]
                        SET [FullName] = @FullName,
                            [MobileNo] = @MobileNo,
                            [Currency] = @Currency,
                            [MonthlyBudgetLimit] = @MonthlyBudgetLimit
                        WHERE [UserId] = @UserId";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@FullName", model.FullName.Trim());
            cmd.Parameters.AddWithValue("@MobileNo", (object?)model.MobileNo?.Trim() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Currency", model.Currency);
            cmd.Parameters.AddWithValue("@MonthlyBudgetLimit", model.MonthlyBudgetLimit);
            cmd.Parameters.AddWithValue("@UserId", model.UserId);

            return cmd.ExecuteNonQuery() > 0;
        }

        public bool ChangePassword(int userId, string currentPassword, string newPassword)
        {
            using var conn = _db.GetConnection();
            var verifySql = "SELECT [PasswordHash] FROM [Users] WHERE [UserId] = @UserId";
            using (var verifyCmd = new SqlCommand(verifySql, conn))
            {
                verifyCmd.Parameters.AddWithValue("@UserId", userId);
                var currentStoredHash = verifyCmd.ExecuteScalar()?.ToString();
                if (currentStoredHash == null || !string.Equals(currentStoredHash, DatabaseHelper.HashPassword(currentPassword), StringComparison.OrdinalIgnoreCase))
                {
                    throw new ExpenseTrackerException("Current password does not match.", "EXP_ERR_INVALID_PASSWORD");
                }
            }

            var updateSql = "UPDATE [Users] SET [PasswordHash] = @NewHash WHERE [UserId] = @UserId";
            using (var updateCmd = new SqlCommand(updateSql, conn))
            {
                updateCmd.Parameters.AddWithValue("@NewHash", DatabaseHelper.HashPassword(newPassword));
                updateCmd.Parameters.AddWithValue("@UserId", userId);
                return updateCmd.ExecuteNonQuery() > 0;
            }
        }

        private static User MapUserFromReader(SqlDataReader reader)
        {
            return new User
            {
                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                EnrollmentNo = reader.GetString(reader.GetOrdinal("EnrollmentNo")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
                MobileNo = reader.IsDBNull(reader.GetOrdinal("MobileNo")) ? null : reader.GetString(reader.GetOrdinal("MobileNo")),
                Currency = reader.GetString(reader.GetOrdinal("Currency")),
                MonthlyBudgetLimit = reader.GetDecimal(reader.GetOrdinal("MonthlyBudgetLimit")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
            };
        }
    }
}

using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace PersonalExpenseTracker.Data
{
    /// <summary>
    /// Pure ADO.NET Helper demonstrating CO4 - Lab 8: ADO.NET & CRUD Operations.
    /// Uses SqlConnection, SqlCommand, SqlParameter, SqlDataReader, and SqlTransaction.
    /// Handles database auto-creation on localdb, table creation, and initial data seeding.
    /// </summary>
    public class DatabaseHelper
    {
        private readonly string _connectionString;
        private readonly string _masterConnectionString;

        public DatabaseHelper(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection") 
                ?? "Server=(localdb)\\mssqllocaldb;Database=PersonalExpenseTrackerDb;Trusted_Connection=True;TrustServerCertificate=True;";

            var builder = new SqlConnectionStringBuilder(_connectionString)
            {
                InitialCatalog = "master"
            };
            _masterConnectionString = builder.ConnectionString;
        }

        /// <summary>
        /// Returns an open SqlConnection to PersonalExpenseTrackerDb database.
        /// (Lab 8: ADO.NET Connection Management)
        /// </summary>
        public SqlConnection GetConnection()
        {
            var conn = new SqlConnection(_connectionString);
            conn.Open();
            return conn;
        }

        /// <summary>
        /// Hashes passwords using SHA256 for secure storage.
        /// </summary>
        public static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }

        /// <summary>
        /// Automatically checks if the database and tables exist; if not, creates them and seeds default data.
        /// Runs automatically at application startup.
        /// </summary>
        public void InitializeDatabase()
        {
            try
            {
                // 1. Ensure PersonalExpenseTrackerDb database exists on localdb
                using (var masterConn = new SqlConnection(_masterConnectionString))
                {
                    masterConn.Open();
                    var checkDbSql = @"
                        IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'PersonalExpenseTrackerDb')
                        BEGIN
                            CREATE DATABASE [PersonalExpenseTrackerDb];
                        END";
                    using var cmd = new SqlCommand(checkDbSql, masterConn);
                    cmd.ExecuteNonQuery();
                }

                // 2. Create tables inside PersonalExpenseTrackerDb
                using (var conn = GetConnection())
                {
                    var createSchemaSql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
                    BEGIN
                        CREATE TABLE [Users] (
                            [UserId] INT IDENTITY(1,1) PRIMARY KEY,
                            [FullName] NVARCHAR(100) NOT NULL,
                            [EnrollmentNo] NVARCHAR(20) NOT NULL,
                            [Email] NVARCHAR(100) NOT NULL UNIQUE,
                            [PasswordHash] NVARCHAR(256) NOT NULL,
                            [MobileNo] NVARCHAR(15) NULL,
                            [Currency] NVARCHAR(10) NOT NULL DEFAULT N'₹',
                            [MonthlyBudgetLimit] DECIMAL(18,2) NOT NULL DEFAULT 25000.00,
                            [CreatedAt] DATETIME NOT NULL DEFAULT GETDATE()
                        );
                    END

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Accounts')
                    BEGIN
                        CREATE TABLE [Accounts] (
                            [AccountId] INT IDENTITY(1,1) PRIMARY KEY,
                            [UserId] INT NOT NULL FOREIGN KEY REFERENCES [Users]([UserId]) ON DELETE CASCADE,
                            [AccountName] NVARCHAR(50) NOT NULL,
                            [AccountType] NVARCHAR(30) NOT NULL DEFAULT 'Bank',
                            [Balance] DECIMAL(18,2) NOT NULL DEFAULT 0.00,
                            [AccountNumber] NVARCHAR(30) NULL,
                            [CreatedAt] DATETIME NOT NULL DEFAULT GETDATE()
                        );
                    END

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Categories')
                    BEGIN
                        CREATE TABLE [Categories] (
                            [CategoryId] INT IDENTITY(1,1) PRIMARY KEY,
                            [UserId] INT NULL FOREIGN KEY REFERENCES [Users]([UserId]),
                            [Name] NVARCHAR(50) NOT NULL,
                            [Type] NVARCHAR(10) NOT NULL DEFAULT 'Expense',
                            [Icon] NVARCHAR(50) NOT NULL DEFAULT 'bi-tag',
                            [Color] NVARCHAR(20) NOT NULL DEFAULT '#4f46e5',
                            [BudgetLimit] DECIMAL(18,2) NOT NULL DEFAULT 0.00
                        );
                    END

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Transactions')
                    BEGIN
                        CREATE TABLE [Transactions] (
                            [TransactionId] INT IDENTITY(1,1) PRIMARY KEY,
                            [UserId] INT NOT NULL FOREIGN KEY REFERENCES [Users]([UserId]),
                            [AccountId] INT NOT NULL FOREIGN KEY REFERENCES [Accounts]([AccountId]),
                            [CategoryId] INT NOT NULL FOREIGN KEY REFERENCES [Categories]([CategoryId]),
                            [Type] NVARCHAR(10) NOT NULL,
                            [Amount] DECIMAL(18,2) NOT NULL,
                            [TransactionDate] DATETIME NOT NULL,
                            [Description] NVARCHAR(255) NOT NULL,
                            [PaymentMode] NVARCHAR(30) NOT NULL DEFAULT 'UPI',
                            [Notes] NVARCHAR(MAX) NULL,
                            [ReceiptPath] NVARCHAR(255) NULL,
                            [CreatedAt] DATETIME NOT NULL DEFAULT GETDATE()
                        );
                    END

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Budgets')
                    BEGIN
                        CREATE TABLE [Budgets] (
                            [BudgetId] INT IDENTITY(1,1) PRIMARY KEY,
                            [UserId] INT NOT NULL FOREIGN KEY REFERENCES [Users]([UserId]),
                            [CategoryId] INT NOT NULL FOREIGN KEY REFERENCES [Categories]([CategoryId]),
                            [Month] INT NOT NULL,
                            [Year] INT NOT NULL,
                            [AllocatedAmount] DECIMAL(18,2) NOT NULL,
                            [AlertThresholdPercent] INT NOT NULL DEFAULT 80,
                            CONSTRAINT UQ_User_Category_Month UNIQUE([UserId], [CategoryId], [Month], [Year])
                        );
                    END
                    ";

                    using (var createCmd = new SqlCommand(createSchemaSql, conn))
                    {
                        createCmd.ExecuteNonQuery();
                    }

                    // Automatic fix: clean any previous encoding mojibake in Currency column
                    var fixCurrencySql = "UPDATE [Users] SET [Currency] = N'₹' WHERE [Currency] LIKE '%â%' OR [Currency] = ''";
                    using (var fixCmd = new SqlCommand(fixCurrencySql, conn))
                    {
                        fixCmd.ExecuteNonQuery();
                    }

                    // 3. Seed Default Categories if empty
                    var countCategoriesSql = "SELECT COUNT(*) FROM [Categories]";
                    using (var countCmd = new SqlCommand(countCategoriesSql, conn))
                    {
                        int count = (int)countCmd.ExecuteScalar()!;
                        if (count == 0)
                        {
                            SeedDefaultCategories(conn);
                        }
                    }

                    // 4. Seed Team Members (Yash Sejpal & Dhyey Bhimani) if not present
                    SeedTeamUsers(conn);
                }
            }
            catch (Exception ex)
            {
                // In local dev, log error to console so it does not silently fail
                Console.WriteLine($"[DatabaseHelper] Database initialization note: {ex.Message}");
            }
        }

        private void SeedDefaultCategories(SqlConnection conn)
        {
            var insertCategoriesSql = @"
                INSERT INTO [Categories] ([UserId], [Name], [Type], [Icon], [Color], [BudgetLimit]) VALUES
                -- Income Categories
                (NULL, 'Salary', 'Income', 'bi-cash-coin', '#10b981', 0),
                (NULL, 'Freelance & Projects', 'Income', 'bi-laptop', '#06b6d4', 0),
                (NULL, 'Allowance & Stipend', 'Income', 'bi-wallet2', '#8b5cf6', 0),
                (NULL, 'Investment Returns', 'Income', 'bi-graph-up-arrow', '#f59e0b', 0),
                (NULL, 'Other Income', 'Income', 'bi-plus-circle', '#64748b', 0),
                -- Expense Categories
                (NULL, 'Food & Dining', 'Expense', 'bi-cup-hot', '#ef4444', 8000),
                (NULL, 'Rent & Housing', 'Expense', 'bi-house-door', '#f97316', 7000),
                (NULL, 'Transport & Fuel', 'Expense', 'bi-car-front', '#eab308', 3000),
                (NULL, 'College & Books', 'Expense', 'bi-book', '#3b82f6', 4000),
                (NULL, 'Entertainment & Movies', 'Expense', 'bi-film', '#ec4899', 2500),
                (NULL, 'Shopping & Personal', 'Expense', 'bi-bag', '#a855f7', 3500),
                (NULL, 'Healthcare & Medical', 'Expense', 'bi-heart-pulse', '#14b8a6', 2000),
                (NULL, 'Bills & Utilities', 'Expense', 'bi-receipt', '#6366f1', 2500);
            ";
            using var cmd = new SqlCommand(insertCategoriesSql, conn);
            cmd.ExecuteNonQuery();
        }

        private void SeedTeamUsers(SqlConnection conn)
        {
            var checkUserSql = "SELECT COUNT(*) FROM [Users] WHERE [Email] = @Email";
            using (var cmd = new SqlCommand(checkUserSql, conn))
            {
                cmd.Parameters.AddWithValue("@Email", "yash.sejpal133631@marwadiuniversity.ac.in");
                int userCount = (int)cmd.ExecuteScalar()!;
                if (userCount == 0)
                {
                    // Create Yash Sejpal (Team Leader)
                    var insertYashSql = @"
                        INSERT INTO [Users] ([FullName], [EnrollmentNo], [Email], [PasswordHash], [MobileNo], [Currency], [MonthlyBudgetLimit])
                        VALUES (@FullName, @EnrollmentNo, @Email, @PasswordHash, @MobileNo, @Currency, @MonthlyBudgetLimit);
                        SELECT SCOPE_IDENTITY();";

                    int yashId;
                    using (var yashCmd = new SqlCommand(insertYashSql, conn))
                    {
                        yashCmd.Parameters.AddWithValue("@FullName", "Yash Sejpal");
                        yashCmd.Parameters.AddWithValue("@EnrollmentNo", "92400103552");
                        yashCmd.Parameters.AddWithValue("@Email", "yash.sejpal133631@marwadiuniversity.ac.in");
                        yashCmd.Parameters.AddWithValue("@PasswordHash", HashPassword("Password@123"));
                        yashCmd.Parameters.AddWithValue("@MobileNo", "9099781887");
                        yashCmd.Parameters.AddWithValue("@Currency", "₹");
                        yashCmd.Parameters.AddWithValue("@MonthlyBudgetLimit", 30000.00m);
                        yashId = Convert.ToInt32(yashCmd.ExecuteScalar());
                    }

                    // Seed Yash's Accounts
                    SeedAccountsAndTransactionsForUser(conn, yashId);
                }
            }

            // Check Dhyey Bhimani
            using (var cmd = new SqlCommand(checkUserSql, conn))
            {
                cmd.Parameters.AddWithValue("@Email", "dhyey.bhimani@marwadiuniversity.ac.in");
                int userCount = (int)cmd.ExecuteScalar()!;
                if (userCount == 0)
                {
                    // Create Dhyey Bhimani (Team Member)
                    var insertDhyeySql = @"
                        INSERT INTO [Users] ([FullName], [EnrollmentNo], [Email], [PasswordHash], [MobileNo], [Currency], [MonthlyBudgetLimit])
                        VALUES (@FullName, @EnrollmentNo, @Email, @PasswordHash, @MobileNo, @Currency, @MonthlyBudgetLimit);
                        SELECT SCOPE_IDENTITY();";

                    int dhyeyId;
                    using (var dhyeyCmd = new SqlCommand(insertDhyeySql, conn))
                    {
                        dhyeyCmd.Parameters.AddWithValue("@FullName", "Dhyey Bhimani");
                        dhyeyCmd.Parameters.AddWithValue("@EnrollmentNo", "92400103048");
                        dhyeyCmd.Parameters.AddWithValue("@Email", "dhyey.bhimani@marwadiuniversity.ac.in");
                        dhyeyCmd.Parameters.AddWithValue("@PasswordHash", HashPassword("Password@123"));
                        dhyeyCmd.Parameters.AddWithValue("@MobileNo", "9876543210");
                        dhyeyCmd.Parameters.AddWithValue("@Currency", "₹");
                        dhyeyCmd.Parameters.AddWithValue("@MonthlyBudgetLimit", 25000.00m);
                        dhyeyId = Convert.ToInt32(dhyeyCmd.ExecuteScalar());
                    }

                    // Seed Dhyey's Accounts
                    SeedAccountsAndTransactionsForUser(conn, dhyeyId);
                }
            }
        }

        private void SeedAccountsAndTransactionsForUser(SqlConnection conn, int userId)
        {
            // Create 3 Accounts: Cash, Bank, UPI
            var insertAccSql = @"
                INSERT INTO [Accounts] ([UserId], [AccountName], [AccountType], [Balance], [AccountNumber]) VALUES
                (@UserId, 'SBI Savings Bank A/c', 'Bank', 45000.00, 'SBI-4492-8812'),
                (@UserId, 'GPay / UPI Wallet', 'UPI', 12500.00, 'upi@oksbi'),
                (@UserId, 'Cash on Hand', 'Cash', 3500.00, NULL);
                SELECT TOP 1 [AccountId] FROM [Accounts] WHERE [UserId] = @UserId ORDER BY [AccountId] ASC;
            ";

            int bankAccId;
            using (var accCmd = new SqlCommand(insertAccSql, conn))
            {
                accCmd.Parameters.AddWithValue("@UserId", userId);
                bankAccId = Convert.ToInt32(accCmd.ExecuteScalar());
            }

            // Retrieve category IDs
            int salaryCatId = 1, freelanceCatId = 2, stipendCatId = 3, foodCatId = 6, rentCatId = 7, transportCatId = 8, collegeCatId = 9, entertainmentCatId = 10, shoppingCatId = 11;
            using (var catCmd = new SqlCommand("SELECT [CategoryId], [Name] FROM [Categories] WHERE [UserId] IS NULL", conn))
            using (var reader = catCmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var id = reader.GetInt32(0);
                    var name = reader.GetString(1);
                    if (name == "Salary") salaryCatId = id;
                    else if (name == "Freelance & Projects") freelanceCatId = id;
                    else if (name == "Allowance & Stipend") stipendCatId = id;
                    else if (name == "Food & Dining") foodCatId = id;
                    else if (name == "Rent & Housing") rentCatId = id;
                    else if (name == "Transport & Fuel") transportCatId = id;
                    else if (name == "College & Books") collegeCatId = id;
                    else if (name == "Entertainment & Movies") entertainmentCatId = id;
                    else if (name == "Shopping & Personal") shoppingCatId = id;
                }
            }

            var now = DateTime.Today;

            // Seed Sample Transactions (Income & Expense)
            var insertTxSql = @"
                INSERT INTO [Transactions] ([UserId], [AccountId], [CategoryId], [Type], [Amount], [TransactionDate], [Description], [PaymentMode], [Notes]) VALUES
                (@UserId, @AccountId, @SalaryCat, 'Income', 35000.00, @Date1, 'Monthly Internship Stipend', 'NetBanking', 'Direct credit from university internship'),
                (@UserId, @AccountId, @FreelanceCat, 'Income', 12000.00, @Date2, '.NET Web App Project Payment', 'UPI', 'Freelance milestone 1 client payment'),
                (@UserId, @AccountId, @RentCat, 'Expense', 6500.00, @Date3, 'Monthly Hostel / Flat Rent', 'NetBanking', 'Paid to landlord'),
                (@UserId, @AccountId, @FoodCat, 'Expense', 1250.00, @Date4, 'Campus Cafeteria & Dinner', 'UPI', 'Mess fees and dinner with friends'),
                (@UserId, @AccountId, @FoodCat, 'Expense', 650.00, @Date5, 'Dominos Pizza Party', 'UPI', 'Celebrated mini project submission'),
                (@UserId, @AccountId, @CollegeCat, 'Expense', 1800.00, @Date6, 'C# & ASP.NET Reference Books', 'Card', 'Purchased from campus bookstore'),
                (@UserId, @AccountId, @TransportCat, 'Expense', 800.00, @Date7, 'Bus Pass & Auto Rickshaw Fare', 'Cash', 'Weekly commute to college'),
                (@UserId, @AccountId, @EntertainmentCat, 'Expense', 950.00, @Date8, 'Movie Tickets & Snacks', 'UPI', 'Weekend cinema trip'),
                (@UserId, @AccountId, @ShoppingCat, 'Expense', 2200.00, @Date9, 'New Formal Shirts for Viva', 'Card', 'Shopping for campus placements');
            ";

            using (var txCmd = new SqlCommand(insertTxSql, conn))
            {
                txCmd.Parameters.AddWithValue("@UserId", userId);
                txCmd.Parameters.AddWithValue("@AccountId", bankAccId);
                txCmd.Parameters.AddWithValue("@SalaryCat", salaryCatId);
                txCmd.Parameters.AddWithValue("@FreelanceCat", freelanceCatId);
                txCmd.Parameters.AddWithValue("@RentCat", rentCatId);
                txCmd.Parameters.AddWithValue("@FoodCat", foodCatId);
                txCmd.Parameters.AddWithValue("@CollegeCat", collegeCatId);
                txCmd.Parameters.AddWithValue("@TransportCat", transportCatId);
                txCmd.Parameters.AddWithValue("@EntertainmentCat", entertainmentCatId);
                txCmd.Parameters.AddWithValue("@ShoppingCat", shoppingCatId);

                txCmd.Parameters.AddWithValue("@Date1", now.AddDays(-15));
                txCmd.Parameters.AddWithValue("@Date2", now.AddDays(-10));
                txCmd.Parameters.AddWithValue("@Date3", now.AddDays(-8));
                txCmd.Parameters.AddWithValue("@Date4", now.AddDays(-5));
                txCmd.Parameters.AddWithValue("@Date5", now.AddDays(-3));
                txCmd.Parameters.AddWithValue("@Date6", now.AddDays(-2));
                txCmd.Parameters.AddWithValue("@Date7", now.AddDays(-1));
                txCmd.Parameters.AddWithValue("@Date8", now);
                txCmd.Parameters.AddWithValue("@Date9", now);

                txCmd.ExecuteNonQuery();
            }

            // Seed Budgets for the current month
            var insertBudgetsSql = @"
                INSERT INTO [Budgets] ([UserId], [CategoryId], [Month], [Year], [AllocatedAmount], [AlertThresholdPercent]) VALUES
                (@UserId, @FoodCat, @Month, @Year, 6000.00, 80),
                (@UserId, @RentCat, @Month, @Year, 7000.00, 90),
                (@UserId, @TransportCat, @Month, @Year, 2500.00, 80),
                (@UserId, @EntertainmentCat, @Month, @Year, 2000.00, 75),
                (@UserId, @CollegeCat, @Month, @Year, 3500.00, 80);
            ";

            using (var bCmd = new SqlCommand(insertBudgetsSql, conn))
            {
                bCmd.Parameters.AddWithValue("@UserId", userId);
                bCmd.Parameters.AddWithValue("@FoodCat", foodCatId);
                bCmd.Parameters.AddWithValue("@RentCat", rentCatId);
                bCmd.Parameters.AddWithValue("@TransportCat", transportCatId);
                bCmd.Parameters.AddWithValue("@EntertainmentCat", entertainmentCatId);
                bCmd.Parameters.AddWithValue("@CollegeCat", collegeCatId);
                bCmd.Parameters.AddWithValue("@Month", now.Month);
                bCmd.Parameters.AddWithValue("@Year", now.Year);
                bCmd.ExecuteNonQuery();
            }
        }
    }
}

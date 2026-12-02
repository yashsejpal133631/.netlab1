using System;

namespace PersonalExpenseTracker.Models.Domain
{
    /// <summary>
    /// Abstract Base Class demonstrating CO1 - Lab 2: Inheritance, Interface & Polymorphism.
    /// Provides common contracts, virtual/abstract methods, and shared transaction properties.
    /// </summary>
    public abstract class TransactionBase
    {
        public int TransactionId { get; set; }
        public int UserId { get; set; }
        public int AccountId { get; set; }
        public int CategoryId { get; set; }
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; } = DateTime.Now;
        public string? Description { get; set; }
        public string PaymentMode { get; set; } = "UPI"; // UPI, NetBanking, Cash, Card
        public string? Notes { get; set; }

        protected TransactionBase() { }

        protected TransactionBase(int transactionId, int userId, int accountId, int categoryId, decimal amount, DateTime date, string? description)
        {
            TransactionId = transactionId;
            UserId = userId;
            AccountId = accountId;
            CategoryId = categoryId;
            Amount = amount;
            TransactionDate = date;
            Description = description;
        }

        /// <summary>
        /// Abstract method to calculate the net financial impact on the account balance.
        /// Derived classes (Income vs Expense) provide polymorphic implementations.
        /// (Lab 2: Polymorphism)
        /// </summary>
        public abstract decimal CalculateBalanceImpact();

        /// <summary>
        /// Virtual method providing summary representation, can be overridden by subclasses.
        /// (Lab 2: Polymorphism)
        /// </summary>
        public virtual string GetTransactionSummary()
        {
            return $"[{TransactionDate:dd-MMM-yyyy}] {Description} - ₹{Amount:N2} via {PaymentMode}";
        }

        /// <summary>
        /// Abstract property identifying transaction type.
        /// </summary>
        public abstract string TransactionType { get; }
    }

    /// <summary>
    /// Derived class for Income Transactions.
    /// Demonstrates CO1 - Lab 2: Inheritance & Method Overriding (Polymorphism).
    /// </summary>
    public class IncomeTransaction : TransactionBase
    {
        public string? SourceEmployer { get; set; }

        public IncomeTransaction() { }

        public IncomeTransaction(int transactionId, int userId, int accountId, int categoryId, decimal amount, DateTime date, string? description, string? source = null)
            : base(transactionId, userId, accountId, categoryId, amount, date, description)
        {
            SourceEmployer = source;
        }

        public override string TransactionType => "Income";

        /// <summary>
        /// Income POSITIVELY impacts (credits) the balance.
        /// </summary>
        public override decimal CalculateBalanceImpact()
        {
            return +Math.Abs(Amount);
        }

        public override string GetTransactionSummary()
        {
            return $"[INCOME +₹{Amount:N2}] {Description} credited to Account via {PaymentMode} on {TransactionDate:dd-MMM-yyyy}";
        }
    }

    /// <summary>
    /// Derived class for Expense Transactions.
    /// Demonstrates CO1 - Lab 2: Inheritance & Method Overriding (Polymorphism).
    /// </summary>
    public class ExpenseTransaction : TransactionBase
    {
        public bool IsTaxDeductible { get; set; }
        public string? MerchantName { get; set; }

        public ExpenseTransaction() { }

        public ExpenseTransaction(int transactionId, int userId, int accountId, int categoryId, decimal amount, DateTime date, string? description, string? merchant = null)
            : base(transactionId, userId, accountId, categoryId, amount, date, description)
        {
            MerchantName = merchant;
        }

        public override string TransactionType => "Expense";

        /// <summary>
        /// Expense NEGATIVELY impacts (debits) the balance.
        /// </summary>
        public override decimal CalculateBalanceImpact()
        {
            return -Math.Abs(Amount);
        }

        public override string GetTransactionSummary()
        {
            return $"[EXPENSE -₹{Amount:N2}] {Description} paid via {PaymentMode} on {TransactionDate:dd-MMM-yyyy}";
        }
    }

    /// <summary>
    /// Concrete Transaction entity class mapping database row and presentation models.
    /// </summary>
    public class Transaction
    {
        public int TransactionId { get; set; }
        public int UserId { get; set; }
        public int AccountId { get; set; }
        public int CategoryId { get; set; }
        public string Type { get; set; } = "Expense"; // "Income" or "Expense"
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; } = DateTime.Now;
        public string? Description { get; set; }
        public string PaymentMode { get; set; } = "UPI";
        public string? Notes { get; set; }
        public string? ReceiptPath { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Joined / Navigation properties for UI display (Lab 8: ADO.NET Joins)
        public string AccountName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string CategoryIcon { get; set; } = "bi-tag";
        public string CategoryColor { get; set; } = "#4f46e5";

        public bool IsIncome => string.Equals(Type, "Income", StringComparison.OrdinalIgnoreCase);
        public bool IsExpense => string.Equals(Type, "Expense", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Converts entity to polymorphic Domain Object (Lab 2: Polymorphism demonstration).
        /// </summary>
        public TransactionBase ToDomainObject()
        {
            if (IsIncome)
            {
                return new IncomeTransaction(TransactionId, UserId, AccountId, CategoryId, Amount, TransactionDate, Description)
                {
                    PaymentMode = PaymentMode,
                    Notes = Notes
                };
            }
            else
            {
                return new ExpenseTransaction(TransactionId, UserId, AccountId, CategoryId, Amount, TransactionDate, Description)
                {
                    PaymentMode = PaymentMode,
                    Notes = Notes
                };
            }
        }
    }
}

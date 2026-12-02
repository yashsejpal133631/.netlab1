using System;

namespace PersonalExpenseTracker.Exceptions
{
    /// <summary>
    /// Base custom exception for the Personal Expense Tracker application.
    /// Demonstrates CO1 - Lab 3: Exception Handling and Custom Exception Hierarchies.
    /// </summary>
    public class ExpenseTrackerException : Exception
    {
        public string ErrorCode { get; }

        public ExpenseTrackerException(string message, string errorCode = "EXP_ERR_GENERIC")
            : base(message)
        {
            ErrorCode = errorCode;
        }

        public ExpenseTrackerException(string message, Exception innerException, string errorCode = "EXP_ERR_GENERIC")
            : base(message, innerException)
        {
            ErrorCode = errorCode;
        }
    }

    /// <summary>
    /// Thrown when an expense or transfer exceeds the available account balance.
    /// (Lab 3: Exception Handling)
    /// </summary>
    public class InsufficientFundsException : ExpenseTrackerException
    {
        public decimal AvailableBalance { get; }
        public decimal AttemptedAmount { get; }

        public InsufficientFundsException(decimal availableBalance, decimal attemptedAmount)
            : base($"Insufficient funds! Available balance is ₹{availableBalance:N2}, but attempted amount is ₹{attemptedAmount:N2}.", "EXP_ERR_INSUFFICIENT_FUNDS")
        {
            AvailableBalance = availableBalance;
            AttemptedAmount = attemptedAmount;
        }
    }

    /// <summary>
    /// Thrown when a transaction causes spending in a category or month to breach the defined budget limit.
    /// (Lab 3: Exception Handling)
    /// </summary>
    public class BudgetLimitExceededException : ExpenseTrackerException
    {
        public string CategoryName { get; }
        public decimal BudgetLimit { get; }
        public decimal NewTotalSpent { get; }

        public BudgetLimitExceededException(string categoryName, decimal budgetLimit, decimal newTotalSpent)
            : base($"Budget Alert: Recording this transaction pushes '{categoryName}' spending to ₹{newTotalSpent:N2}, exceeding the budget limit of ₹{budgetLimit:N2}!", "EXP_ERR_BUDGET_EXCEEDED")
        {
            CategoryName = categoryName;
            BudgetLimit = budgetLimit;
            NewTotalSpent = newTotalSpent;
        }
    }

    /// <summary>
    /// Thrown when transaction amount is zero, negative, or unreasonably high.
    /// (Lab 3: Exception Handling)
    /// </summary>
    public class InvalidTransactionAmountException : ExpenseTrackerException
    {
        public decimal InvalidAmount { get; }

        public InvalidTransactionAmountException(decimal invalidAmount, string reason = "Amount must be strictly greater than zero.")
            : base($"Invalid transaction amount of ₹{invalidAmount:N2}: {reason}", "EXP_ERR_INVALID_AMOUNT")
        {
            InvalidAmount = invalidAmount;
        }
    }

    /// <summary>
    /// Thrown when attempting to add a category with a duplicate name.
    /// (Lab 3: Exception Handling)
    /// </summary>
    public class DuplicateCategoryException : ExpenseTrackerException
    {
        public string CategoryName { get; }

        public DuplicateCategoryException(string categoryName)
            : base($"Category '{categoryName}' already exists in your account.", "EXP_ERR_DUPLICATE_CATEGORY")
        {
            CategoryName = categoryName;
        }
    }

    /// <summary>
    /// Thrown when a requested record (Transaction, Category, Account) cannot be found in the database.
    /// (Lab 3: Exception Handling)
    /// </summary>
    public class RecordNotFoundException : ExpenseTrackerException
    {
        public string EntityName { get; }
        public object Identifier { get; }

        public RecordNotFoundException(string entityName, object id)
            : base($"{entityName} with ID '{id}' was not found.", "EXP_ERR_NOT_FOUND")
        {
            EntityName = entityName;
            Identifier = id;
        }
    }
}

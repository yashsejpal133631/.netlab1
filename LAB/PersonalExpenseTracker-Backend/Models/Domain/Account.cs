using System;

namespace PersonalExpenseTracker.Models.Domain
{
    /// <summary>
    /// Account / Wallet Domain Model.
    /// Demonstrates CO1 - Lab 1: OOP Concepts (Class, Object, Constructor, Access Modifiers).
    /// </summary>
    public class Account
    {
        private int _accountId;
        private int _userId;
        private string _accountName = string.Empty;
        private string _accountType = "Bank"; // Bank, Cash, UPI, CreditCard
        private decimal _balance;
        private string? _accountNumber;
        private DateTime _createdAt = DateTime.Now;

        public Account() { }

        public Account(int accountId, int userId, string accountName, string accountType, decimal balance, string? accountNumber = null)
        {
            _accountId = accountId;
            _userId = userId;
            _accountName = accountName;
            _accountType = accountType;
            _balance = balance;
            _accountNumber = accountNumber;
            _createdAt = DateTime.Now;
        }

        public int AccountId { get => _accountId; set => _accountId = value; }
        public int UserId { get => _userId; set => _userId = value; }
        public string AccountName { get => _accountName; set => _accountName = value?.Trim() ?? string.Empty; }
        public string AccountType { get => _accountType; set => _accountType = value ?? "Bank"; }
        public decimal Balance { get => _balance; set => _balance = value; }
        public string? AccountNumber { get => _accountNumber; set => _accountNumber = value; }
        public DateTime CreatedAt { get => _createdAt; set => _createdAt = value; }

        public void Credit(decimal amount)
        {
            if (amount <= 0) throw new ArgumentException("Credit amount must be positive.");
            _balance += amount;
        }

        public void Debit(decimal amount)
        {
            if (amount <= 0) throw new ArgumentException("Debit amount must be positive.");
            _balance -= amount;
        }
    }
}

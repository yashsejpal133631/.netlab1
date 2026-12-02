using System;

namespace PersonalExpenseTracker.Models.Domain
{
    /// <summary>
    /// User Domain Model.
    /// Demonstrates CO1 - Lab 1: OOP Concepts (Class, Object, Constructor, Access Modifiers, Encapsulation).
    /// </summary>
    public class User
    {
        // Private backing fields for encapsulation (OOP principle)
        private int _userId;
        private string _fullName = string.Empty;
        private string _enrollmentNo = string.Empty;
        private string _email = string.Empty;
        private string _passwordHash = string.Empty;
        private string? _mobileNo;
        private string _currency = "₹";
        private decimal _monthlyBudgetLimit = 25000.00m;
        private DateTime _createdAt = DateTime.Now;

        // Default Constructor
        public User()
        {
        }

        // Parameterized Constructor
        public User(int userId, string fullName, string enrollmentNo, string email, string passwordHash, string? mobileNo = null, string currency = "₹", decimal monthlyBudgetLimit = 25000m)
        {
            _userId = userId;
            FullName = fullName;
            EnrollmentNo = enrollmentNo;
            Email = email;
            PasswordHash = passwordHash;
            MobileNo = mobileNo;
            Currency = currency;
            MonthlyBudgetLimit = monthlyBudgetLimit;
            _createdAt = DateTime.Now;
        }

        // Public Properties with validation & encapsulation
        public int UserId
        {
            get => _userId;
            set => _userId = value;
        }

        public string FullName
        {
            get => _fullName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Full Name cannot be empty.", nameof(value));
                _fullName = value.Trim();
            }
        }

        public string EnrollmentNo
        {
            get => _enrollmentNo;
            set => _enrollmentNo = value?.Trim() ?? string.Empty;
        }

        public string Email
        {
            get => _email;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || !value.Contains("@"))
                    throw new ArgumentException("A valid email address is required.", nameof(value));
                _email = value.Trim().ToLowerInvariant();
            }
        }

        public string PasswordHash
        {
            get => _passwordHash;
            set => _passwordHash = value ?? string.Empty;
        }

        public string? MobileNo
        {
            get => _mobileNo;
            set => _mobileNo = value?.Trim();
        }

        public string Currency
        {
            get => _currency;
            set => _currency = string.IsNullOrWhiteSpace(value) ? "₹" : value.Trim();
        }

        public decimal MonthlyBudgetLimit
        {
            get => _monthlyBudgetLimit;
            set => _monthlyBudgetLimit = value >= 0 ? value : 0;
        }

        public DateTime CreatedAt
        {
            get => _createdAt;
            set => _createdAt = value;
        }

        // Member function demonstrating business logic
        public string GetGreeting()
        {
            var hour = DateTime.Now.Hour;
            if (hour < 12) return $"Good Morning, {_fullName}!";
            if (hour < 17) return $"Good Afternoon, {_fullName}!";
            return $"Good Evening, {_fullName}!";
        }
    }
}

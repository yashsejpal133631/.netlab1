using System.ComponentModel.DataAnnotations;

namespace PersonalExpenseTracker.Models.ViewModels
{
    /// <summary>
    /// Login View Model demonstrating CO2 - Lab 4: ASP.NET Controls & Validation.
    /// Uses DataAnnotations for client-side and server-side validation.
    /// </summary>
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long.")]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember Me")]
        public bool RememberMe { get; set; } = true;
    }

    /// <summary>
    /// Registration View Model demonstrating CO2 - Lab 4: ASP.NET Controls & Validation.
    /// </summary>
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Full Name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Full Name must be between 3 and 100 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enrollment Number is required.")]
        [StringLength(20, MinimumLength = 8, ErrorMessage = "Enrollment number should be valid.")]
        [Display(Name = "Enrollment Number")]
        public string EnrollmentNo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Please enter a valid mobile number.")]
        [StringLength(15, MinimumLength = 10, ErrorMessage = "Mobile number must be at least 10 digits.")]
        [Display(Name = "Mobile Number")]
        public string? MobileNo { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm Password is required.")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Display(Name = "Preferred Currency")]
        public string Currency { get; set; } = "₹";

        [Display(Name = "Initial Monthly Budget (₹)")]
        [Range(0, 10000000, ErrorMessage = "Monthly budget must be between 0 and 1,00,00,000.")]
        public decimal MonthlyBudgetLimit { get; set; } = 25000;
    }

    /// <summary>
    /// Profile View Model.
    /// </summary>
    public class ProfileViewModel
    {
        public int UserId { get; set; }

        [Required(ErrorMessage = "Full Name is required.")]
        public string FullName { get; set; } = string.Empty;

        public string EnrollmentNo { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        [Phone]
        public string? MobileNo { get; set; }

        public string Currency { get; set; } = "₹";

        [Range(0, 10000000)]
        public decimal MonthlyBudgetLimit { get; set; }

        [DataType(DataType.Password)]
        public string? CurrentPassword { get; set; }

        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "New password must be at least 6 characters.")]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        public string? ConfirmNewPassword { get; set; }
    }
}

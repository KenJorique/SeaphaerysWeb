using System.ComponentModel.DataAnnotations;

namespace Niezken.Models
{
    // ViewModel for user registration (passenger or staff)
    public class RegisterViewModel
    {
        // First name is required for registration
        [Required(ErrorMessage = "First name is required")]
        public string FirstName { get; set; }

        // Last name is required for registration
        [Required(ErrorMessage = "Last name is required")]
        public string LastName { get; set; }

        // Email is required and must match standard email format
        [Required(ErrorMessage = "Email is required")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$",
            ErrorMessage = "Email must be valid (e.g. sample@a.a)")]
        public string Email { get; set; }

        // User role is optional on public registration form
        // Defaults to "Passenger" if not provided
        public string? Role { get; set; }

        // Password is required and must meet complexity requirements
        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{6,}$",
            ErrorMessage = "Password must contain uppercase, lowercase, number, and special character")]
        public string Password { get; set; }

        // Confirmation must match the password
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; }

        // Optional staff-only fields
        // Nullable because passengers will not provide these
        public string? Department { get; set; }
        public string? Position { get; set; }
        public DateTime? StaffHiredDate { get; set; }
    }
}

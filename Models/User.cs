using Microsoft.AspNetCore.Identity;
using Niezken.Models;
using System.ComponentModel.DataAnnotations;

namespace Niezken.Models
{

    // ============================
    // USER ENTITY
    // Represents a user in the system: passengers, staff, or admin
    // ============================
    public class User
    {
        // Primary Key: unique identifier for each user
        [Key]
        public int Id { get; set; } // VERY IMPORTANT

        // First Name: required, cannot be null or empty
        [Required(ErrorMessage = "First name is required")]
        public string FirstName { get; set; }

        // Last Name: required, cannot be null or empty
        [Required(ErrorMessage = "Last name is required")]
        public string LastName { get; set; }

        // Email: required and must be in a valid email format
        [Required(ErrorMessage = "Email is required")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$",
            ErrorMessage = "Email must be valid (e.g. sample@a.a)")]
        public string Email { get; set; }

        // Role: indicates user type (Admin, Staff, Passenger)
        [Required]
        public string Role { get; set; }

        // Account status: true if active, false if deactivated
        public bool IsActive { get; set; } = true;

        // PasswordHash: stores hashed password for security
        [Required]
        public string PasswordHash { get; set; }

        // ============================
        // STAFF-SPECIFIC FIELDS
        // Only used if Role is Staff
        // ============================

        // Department: e.g., Ticketing, Operations, Finance
        public string? Department { get; set; }

        // Position: e.g., Supervisor, Agent
        public string? Position { get; set; }

        // Hire date for staff members
        public DateTime? StaffHiredDate { get; set; }

        // ============================
        // RELATIONSHIPS
        // ============================

        // Navigation property for bookings made by this user
        public ICollection<Booking> Bookings { get; set; }

        // Timestamp for when the account was created
        public DateTime DateCreated { get; set; } = DateTime.UtcNow;
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Niezken.Data;
using Niezken.Models;
using System.Security.Claims;

namespace Niezken.Controllers
{
    // ================================
    // USER CONTROLLER
    // Handles authenticated user actions such as dashboard viewing,
    // profile editing, password changes, booking cancellation/rescheduling
    // ================================
    [Authorize] // Only authenticated users can access any action in this controller
    public class UserController : Controller
    {
        private readonly AppDbContext _context; // EF Core database context

        // Constructor: injects the database context
        public UserController(AppDbContext context)
        {
            _context = context;
        }

        // ============================
        // DASHBOARD
        // Displays user's account info and bookings
        // ============================
        public async Task<IActionResult> Dashboard()
        {
            var email = User.Identity.Name; // get the logged-in user's email

            // Fetch user including their bookings
            var user = await _context.Users
                .Include(u => u.Bookings)
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null) // if user not found, redirect to login
            {
                return RedirectToAction("Login", "Home");
            }

            return View(user); // pass user data to the Dashboard view
        }

        // ============================
        // CANCEL BOOKING
        // Marks a booking as cancelled
        // ============================
        public async Task<IActionResult> Cancel(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);

            if (booking != null)
            {
                booking.Status = "Cancelled"; // update status
                await _context.SaveChangesAsync();

                // Log the activity
                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserEmail = User.Identity.Name,
                    Action = "User Cancelled Booking"
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard"); // return to dashboard
        }

        // ============================
        // RESCHEDULE BOOKING
        // Updates booking date and marks as rescheduled
        // ============================
        [HttpPost]
        public async Task<IActionResult> Reschedule(int id, DateTime newDate)
        {
            var booking = await _context.Bookings.FindAsync(id);

            if (booking != null)
            {
                booking.TravelDate = newDate; // update travel date
                booking.Status = "Rescheduled"; // mark as rescheduled
                await _context.SaveChangesAsync();

                // Log the activity
                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserEmail = User.Identity.Name,
                    Action = "User Rescheduled Booking"
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard");
        }

        // ============================
        // EDIT PROFILE (GET)
        // Returns the edit profile view with current user data
        // ============================
        public async Task<IActionResult> EditProfile()
        {
            var email = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            return View(user);
        }

        // ============================
        // EDIT PROFILE (POST)
        // Updates user profile info
        // ============================
        [HttpPost]
        public async Task<IActionResult> EditProfile(User model)
        {
            var user = await _context.Users.FindAsync(model.Id);

            if (user != null)
            {
                user.FirstName = model.FirstName;
                user.LastName = model.LastName;
                user.Email = model.Email;

                await _context.SaveChangesAsync();

                // Log activity
                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserEmail = User.Identity.Name,
                    Action = "User Updated Profile"
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard");
        }

        // ============================
        // CHANGE PASSWORD
        // Updates the user's password
        // ============================
        [HttpPost]
        public async Task<IActionResult> ChangePassword(int id, string newPassword)
        {
            var user = await _context.Users.FindAsync(id);

            if (user != null)
            {
                user.PasswordHash = HashPassword(newPassword); // hash before storing
                await _context.SaveChangesAsync();

                // Log activity
                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserEmail = User.Identity.Name,
                    Action = "User updated password"
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard");
        }

        // ============================
        // HASH PASSWORD
        // Securely hashes a plain text password using SHA256
        // ============================
        private string HashPassword(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }
    }
}
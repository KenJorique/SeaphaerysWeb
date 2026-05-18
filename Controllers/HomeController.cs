using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Niezken.Data;
using Niezken.Models;
using System.Diagnostics;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Niezken.Controllers
{
    public class HomeController : Controller
    {
        // _logger writes debug/error messages to the console
        private readonly ILogger<HomeController> _logger;

        // _context is the database connection
        private readonly AppDbContext _context;

        // Constructor — ASP.NET injects these automatically
        public HomeController(ILogger<HomeController> logger, AppDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        // --------------------------------------------------------
        // PUBLIC PAGES — visible to everyone, no login required
        // --------------------------------------------------------

        // GET: /Home/Index — the homepage
        public IActionResult Index()
        {
            return View();
        }

        // GET: /Home/Outlets
        public IActionResult Outlets() => View();

        // GET: /Home/Contact
        public IActionResult Contact() => View();

        // GET: /Home/faq
        public IActionResult faq() => View();

        // GET: /Home/Forgot
        public IActionResult Forgot() => View();

        // GET: /Home/AccessDenied
        // Shown when a user tries to access a page they don't have permission for
        public IActionResult AccessDenied()
        {
            return View();
        }

        // --------------------------------------------------------
        // ACCOMMODATION — shows the fleet grid
        // Loads all ships from DB ordered by RouteId.
        // The VIEW groups them by ship name to avoid duplicates
        // (e.g. MV St. Nicholas shows only once even though it has
        // Manila→Cebu and Cebu→Manila as separate DB rows)
        // --------------------------------------------------------
        public async Task<IActionResult> Accommodation()
        {
            // Get all ships ordered by RouteId (1-8)
            var ships = await _context.Ships
                .OrderBy(s => s.RouteId)
                .ToListAsync();

            // Pass full list — the view handles deduplication by ship name
            return View(ships);
        }

        // --------------------------------------------------------
        // ACCOMMODATION DETAILS — shows a single ship's full info
        // id = RouteId (1-8), NOT the DB auto-increment primary key
        //
        // Also loads all route directions for this ship name so the
        // view can show horizontal radio button route selector:
        //   ● Manila → Cebu    ○ Cebu → Manila
        //
        // The passenger picks their direction then clicks Book Now
        // which pre-fills the BookNow search with origin & destination
        // --------------------------------------------------------
        public async Task<IActionResult> AccommodationDetails(int id)
        {
            // Find the first ship matching this RouteId
            // RouteId groups both directions of the same vessel
            // e.g. both "Manila to Cebu" and "Cebu to Manila" rows
            // for MV St. Nicholas have RouteId = 1
            var ship = await _context.Ships
                .FirstOrDefaultAsync(s => s.RouteId == id);

            if (ship == null)
                return NotFound();

            // Get all distinct route directions for this ship name
            // e.g. ["Manila to Cebu", "Cebu to Manila"]
            // These are passed to the view to render the direction radio cards
            var routes = await _context.Ships
                .Where(s => s.Name == ship.Name)
                .Select(s => s.Route)
                .Distinct()
                .ToListAsync();

            // Pass routes via ViewBag — used by the view to show route options
            ViewBag.Routes = routes;

            return View(ship);
        }

        // --------------------------------------------------------
        // REGISTER
        // --------------------------------------------------------

        // GET: /Home/Register — shows the registration form
        [HttpGet]
        public IActionResult Register()
        {
            // If already logged in, redirect away from register page
            if (User.Identity.IsAuthenticated)
            {
                // Admin or Staff go to admin dashboard
                if (User.IsInRole("Admin") || User.IsInRole("Staff"))
                    return RedirectToAction("AdminDashboard", "Admin");

                // Passenger goes to home
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // POST: /Home/Register — processes the registration form
        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            // Check if all fields pass their validation rules
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Check if this email is already registered
            bool emailExists = await _context.Users.AnyAsync(u => u.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError("Email", "Email is already registered.");
                return View(model);
            }

            // Create the new user object
            var user = new User
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                Email = model.Email,
                Role = "Passenger",  // Self-registered users are always Passengers
                IsActive = true,
                PasswordHash = "",
                DateCreated = DateTime.UtcNow  // Set below after user object is created
            };

            // Hash password using PasswordHasher — MUST match what Login uses
            // Do NOT use SHA256 here — Login verifies using PasswordHasher
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, model.Password);

            // Save to database
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Redirect to login after successful registration
            return RedirectToAction("Login");
        }

        // --------------------------------------------------------
        // LOGIN
        // --------------------------------------------------------

        // GET: /Home/Login — shows the login form
        [HttpGet]
        public IActionResult Login()
        {
            // If already logged in, redirect away — no need to log in again
            if (User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin") || User.IsInRole("Staff"))
                    return RedirectToAction("AdminDashboard", "Admin");

                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // POST: /Home/Login — processes the login form
        // returnUrl = the page the user was trying to visit before login
        // e.g. clicking "Select This Vessel" without being logged in
        // stores the booking URL as returnUrl so after login they
        // go directly back to the booking form
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password, string returnUrl = null)
        {
            // Both fields are required
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Email and Password are required.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            // Look up the user by email
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            // No account found with that email
            if (user == null)
            {
                ViewBag.Error = "Invalid email or password.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            // Verify the entered password against the stored hash
            var hasher = new PasswordHasher<User>();
            var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);

            if (result == PasswordVerificationResult.Failed)
            {
                ViewBag.Error = "Invalid email or password.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            // Check if admin has disabled this account
            if (!user.IsActive)
            {
                ViewBag.Error = "Your account has been disabled. Please contact support.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            // --------------------------------------------------------
            // BUILD LOGIN COOKIE (CLAIMS)
            // These are stored in the browser cookie after login:
            //   ClaimTypes.Name = email  → becomes User.Identity.Name
            //   ClaimTypes.Role = role   → enables User.IsInRole()
            // --------------------------------------------------------
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("FirstName", user.FirstName),
            };

            var claimsIdentity = new ClaimsIdentity(
                claims, CookieAuthenticationDefaults.AuthenticationScheme);

            // Sign in — creates the browser cookie
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity)
            );

            // Record this login in the activity log
            _context.ActivityLogs.Add(new ActivityLog
            {
                UserEmail = user.Email,
                Action = "User logged in"
            });
            await _context.SaveChangesAsync();

            // --------------------------------------------------------
            // REDIRECT BASED ON ROLE:
            // Admin/Staff → Admin Dashboard (admin panel)
            // Passenger   → returnUrl if exists, otherwise Home
            // --------------------------------------------------------
            if (user.Role == "Admin" || user.Role == "Staff")
            {
                return RedirectToAction("AdminDashboard", "Admin");
            }
            else if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                // Go back to the page they were trying to visit
                // Url.IsLocalUrl() is a security check to prevent
                // open redirect attacks (redirecting to external sites)
                return Redirect(returnUrl);
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }

        // --------------------------------------------------------
        // LOGOUT
        // --------------------------------------------------------
        public async Task<IActionResult> Logout()
        {
            // Record the logout in activity logs
            _context.ActivityLogs.Add(new ActivityLog
            {
                UserEmail = User.Identity?.Name ?? "Unknown",
                Action = "User logged out"
            });
            await _context.SaveChangesAsync();

            // Delete the authentication cookie — user is now logged out
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // Redirect to the public home page
            return RedirectToAction("Index");
        }

        // --------------------------------------------------------
        // ERROR PAGE
        // --------------------------------------------------------
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
      
        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Niezken.Data;
using Niezken.Models;

namespace Niezken.Controllers
{
    // Only Admin and Staff roles can access any action in this controller
    [Authorize(Roles = "Admin, Staff")]

    public class AdminController : Controller
    {
        // _context lets us talk to the database
        private readonly AppDbContext _context;

        // _env gives us access to the web server's file paths (used for image uploads)
        private readonly IWebHostEnvironment _env;

        // The 4 accommodation types that are auto-created for every new ship.
        // Stored as a constant list so it's easy to change in one place if needed.
        // The 3 accommodation types auto-created for every new ship.
        // Stored here so it's easy to update in one place.
        private static readonly string[] AccommodationTypes =
            { "Cabin", "Sea View", "Suite" };

        // Constructor — ASP.NET automatically injects these when the controller is created
        public AdminController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // ============================================================
        // DASHBOARD
        // Shows summary counts, charts, popular routes, recent bookings
        // ============================================================
        public async Task<IActionResult> AdminDashboard()
        {
            // Count total passengers (not admins/staff)
            ViewBag.TotalUsers = await _context.Users
                 .Where(u => u.Role == "Passenger")
                 .CountAsync();

            // Count active passengers only
            ViewBag.ActiveUsers = await _context.Users
                .Where(u => u.Role == "Passenger" && u.IsActive)
                .CountAsync();

            // Count inactive passengers only
            ViewBag.InactiveUsers = await _context.Users
                .Where(u => u.Role == "Passenger" && !u.IsActive)
                .CountAsync();

            // Total bookings across all users
            // This counts only active or rescheduled bookings, effectively "decreasing" the count for cancellations
            ViewBag.TotalBookings = await _context.Bookings
                .Where(b => b.Status != "Cancelled")
                .CountAsync();

            // Total ships registered in the system
            ViewBag.TotalShips = await _context.Ships.CountAsync();

            // --- BOOKINGS PER MONTH (for bar chart) ---
            // Get all bookings and users
            var bookings = await _context.Bookings.ToListAsync();
            var users = await _context.Users
                .Where(u => u.Role == "Passenger") // ✅ exclude admin
                .ToListAsync();

            // Month labels for all 12 months
            string[] monthLabels = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun",
                              "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

            ViewBag.MonthLabels = monthLabels;
            ViewBag.UserMonthLabels = monthLabels;

            // Initialize arrays of 12 elements, default to 0
            var bookingsPerMonth = new int[12];
            var usersPerMonth = new int[12];

            // Group bookings by TravelDate.Month and count per month
            foreach (var g in bookings.GroupBy(b => b.TravelDate.Month))
            {
                bookingsPerMonth[g.Key - 1] = g.Count(); // month 1 is Jan, so index = month-1
            }

            // Group users by DateCreated.Month and count per month
            foreach (var g in users.GroupBy(u => u.DateCreated.Month))
            {
                usersPerMonth[g.Key - 1] = g.Count();
            }

            ViewBag.MonthBookings = bookingsPerMonth;
            ViewBag.UsersPerMonth = usersPerMonth;

            // --- POPULAR ROUTES (top 5 most booked) ---
            ViewBag.PopularRoutes = await _context.Bookings
                .GroupBy(b => b.Route)
                .Select(g => new
                {
                    Route = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(r => r.Count)
                .Take(5)
                .ToListAsync();

            // --- RECENT BOOKINGS (last 5) ---
            var recentBookings = await _context.Bookings
                .Include(b => b.User)
                .OrderByDescending(b => b.TravelDate)
                .Take(5)
                .ToListAsync();

            return View(recentBookings);
        }

        // ============================================================
        // USERS — list, search, filter
        // ============================================================
        public async Task<IActionResult> Users(string query, string role)
        {
            var users = _context.Users.AsQueryable();

            // Filter by role if provided (e.g. "Passenger", "Staff")
            if (!string.IsNullOrEmpty(role))
                users = users.Where(u => u.Role == role);

            // Search by name or email (case-insensitive)
            if (!string.IsNullOrEmpty(query))
            {
                query = query.ToLower();
                users = users.Where(u =>
                    u.Email.ToLower().Contains(query) ||
                    u.FirstName.ToLower().Contains(query) ||
                    u.LastName.ToLower().Contains(query));
            }

            ViewBag.SearchQuery = query;
            ViewBag.Role = role;

            return View(await users.ToListAsync());
        }

        // ============================================================
        // TOGGLE USER STATUS — activate / deactivate a passenger
        // ============================================================
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var user = await _context.Users.FindAsync(id);

            // Only allow toggling Passenger accounts (not Admins or Staff)
            if (user != null && user.Role == "Passenger")
            {
                user.IsActive = !user.IsActive;

                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserEmail = User.Identity.Name,
                    Action = $"Admin changed status of {user.Email}"
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Users");
        }

        // ============================================================
        // DELETE USER
        // ============================================================
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            var currentEmail = User.Identity.Name;
            var currentRole = User.IsInRole("Admin") ? "Admin" : "Staff";

            if (user != null)
            {
                // Staff cannot delete Admin accounts
                if (currentRole == "Staff" && user.Role == "Admin")
                {
                    TempData["ErrorMessage"] = "You do not have permission to delete an admin.";
                    return RedirectToAction("Users");
                }

                // No one can delete their own account
                if (user.Email == currentEmail)
                {
                    TempData["ErrorMessage"] = "You cannot delete your own account.";
                    return RedirectToAction("Users");
                }

                if (user.Role == "Passenger" || currentRole == "Admin")
                {
                    _context.Users.Remove(user);
                    _context.ActivityLogs.Add(new ActivityLog
                    {
                        UserEmail = currentEmail,
                        Action = $"Deleted user: {user.Email} ({user.Role})"
                    });
                    await _context.SaveChangesAsync();
                }
            }

            return RedirectToAction("Users");
        }

        // ============================================================
        // ACTIVITY LOGS — view and search the audit trail
        // ============================================================
        public async Task<IActionResult> ActivityLogs(string search)
        {
            var logs = _context.ActivityLogs.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                logs = logs.Where(l =>
                    l.UserEmail.Contains(search) ||
                    l.Action.Contains(search));
            }

            return View(await logs
                .OrderByDescending(l => l.Date)
                .ToListAsync());
        }

        // ============================================================
        // MY ACCOUNT — shows the currently logged-in admin/staff profile
        // ============================================================
        public async Task<IActionResult> MyAccount()
        {
            var email = User.Identity.Name;
            var admin = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);
            return View(admin);
        }

        // ============================================================
        // MANAGE FLEET (SHIPS) — list all ships
        // ============================================================
        public async Task<IActionResult> Accommodation()
        {
            var ships = await _context.Ships.ToListAsync();
            return View(ships);
        }

        // ============================================================
        // CREATE SHIP — GET
        // Loads the Add Ship form with ports from the database
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> CreateShip()
        {
            // Auto-calculate next RouteId (max existing + 1), start at 1 if empty
            int nextRouteId = _context.Ships.Any()
                ? _context.Ships.Max(s => s.RouteId) + 1
                : 1;

            ViewBag.NextRouteId = nextRouteId;

            // Load port names from the Ports table for the From/To dropdowns.
            // Reflects any ports added or deleted in Manage Ports.
            ViewBag.Ports = await _context.Ports
                .OrderBy(p => p.Name)
                .Select(p => p.Name)
                .ToListAsync();

            var model = new Ship { Name = "", Route = "", Price = 0, Description = "" };
            return View(model);
        }

        // ============================================================
        // CREATE SHIP — POST
        // Saves the new ship AND auto-creates its 4 accommodation rows
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateShip(Ship ship)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Ports = await _context.Ports
                    .OrderBy(p => p.Name)
                    .Select(p => p.Name)
                    .ToListAsync();
                ViewBag.NextRouteId = ship.RouteId;
                return View(ship);
            }

            // Save uploaded image to wwwroot/image/
            if (ship.ImageFile != null)
            {
                string uploads = Path.Combine(_env.WebRootPath, "image");
                string fileName = Guid.NewGuid() + Path.GetExtension(ship.ImageFile.FileName);
                using var fileStream = new FileStream(Path.Combine(uploads, fileName), FileMode.Create);
                await ship.ImageFile.CopyToAsync(fileStream);
                ship.Image = fileName;
            }

            var entity = new Ship
            {
                Name = ship.Name,
                Route = ship.Route,
                Price = ship.Price,
                Description = ship.Description,
                Image = ship.Image,
                RouteId = ship.RouteId,
                DepartureTime = ship.DepartureTime
            };

            _context.Ships.Add(entity);

            // ── AUTO-CREATE ACCOMMODATION ROWS ──
            // Check if accommodation rows already exist for this ship name.
            // (They might already exist if the other direction was added first.)
            // We only create them if none exist yet for this ship name.
            bool accommodationsExist = await _context.Accommodations
                .AnyAsync(a => a.ShipName == ship.Name);

            if (!accommodationsExist)
            {
                // Create 3 accommodation rows (Cabin, Sea View, Suite) with default Price=0.
                // Admin will set the actual prices on the Accommodation Pricing page.
                foreach (var type in AccommodationTypes)
                {
                    _context.Accommodations.Add(new Accommodation
                    {
                        ShipName = ship.Name,
                        Type = type,
                        Price = 0
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Ship added successfully! Remember to set accommodation prices.";
            return RedirectToAction(nameof(Accommodation));
        }

        // ============================================================
        // EDIT SHIP — GET
        // ============================================================
        public async Task<IActionResult> EditShip(int id)
        {
            var ship = await _context.Ships.FindAsync(id);
            if (ship == null)
                return NotFound();

            // Load ports for the From/To dropdowns
            ViewBag.Ports = await _context.Ports
                .OrderBy(p => p.Name)
                .Select(p => p.Name)
                .ToListAsync();

            return View(ship);
        }

        // ============================================================
        // EDIT SHIP — POST
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditShip(int id, Ship ship)
        {
            if (id != ship.Id) return BadRequest();

            var existingShip = await _context.Ships.FindAsync(id);
            if (existingShip == null) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.Ports = await _context.Ports
                    .OrderBy(p => p.Name)
                    .Select(p => p.Name)
                    .ToListAsync();
                return View(ship);
            }

            string originalName = existingShip.Name;

            existingShip.Name = ship.Name;
            existingShip.Route = ship.Route;
            existingShip.Price = ship.Price;
            existingShip.Description = ship.Description;
            existingShip.RouteId = ship.RouteId;
            existingShip.DepartureTime = ship.DepartureTime;

            if (ship.ImageFile != null)
            {
                if (!string.IsNullOrEmpty(existingShip.Image))
                {
                    string oldPath = Path.Combine(_env.WebRootPath, "image", existingShip.Image);
                    if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                }

                string uploads = Path.Combine(_env.WebRootPath, "image");
                string fileName = Guid.NewGuid() + Path.GetExtension(ship.ImageFile.FileName);
                using var stream = new FileStream(Path.Combine(uploads, fileName), FileMode.Create);
                await ship.ImageFile.CopyToAsync(stream);
                existingShip.Image = fileName;
            }

            _context.Ships.Update(existingShip);

            // Sync sibling rows (same vessel, other direction)
            var siblings = await _context.Ships
                .Where(s => s.Name == originalName && s.Id != existingShip.Id)
                .ToListAsync();

            foreach (var sibling in siblings)
            {
                sibling.Name = existingShip.Name;
                sibling.Description = existingShip.Description;
                if (ship.ImageFile != null) sibling.Image = existingShip.Image;
            }

            // If ship name changed, update accommodation rows to use the new name
            if (originalName != existingShip.Name)
            {
                var accommodations = await _context.Accommodations
                    .Where(a => a.ShipName == originalName)
                    .ToListAsync();

                foreach (var acc in accommodations)
                    acc.ShipName = existingShip.Name;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Ship updated successfully!";
            return RedirectToAction(nameof(Accommodation));
        }

        // ============================================================
        // DELETE SHIP — POST
        // Removes the ship, its sibling rows, AND its accommodation rows
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteShip(int id)
        {
            var ship = await _context.Ships.FindAsync(id);
            if (ship == null) return NotFound();

            // Delete image file from disk
            if (!string.IsNullOrEmpty(ship.Image))
            {
                string path = Path.Combine(_env.WebRootPath, "image", ship.Image);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }

            // Delete all ship rows with this name (both directions)
            var allRows = _context.Ships.Where(s => s.Name == ship.Name);
            _context.Ships.RemoveRange(allRows);

            // Delete the 4 accommodation rows for this ship name
            var accommodations = _context.Accommodations
                .Where(a => a.ShipName == ship.Name);
            _context.Accommodations.RemoveRange(accommodations);

            await _context.SaveChangesAsync();

            TempData["Success"] = $"{ship.Name} and all its data were deleted successfully.";
            return RedirectToAction(nameof(Accommodation));
        }

        // ============================================================
        // ACCOMMODATION PRICING — GET
        // Shows all ships with their 4 accommodation rows for editing.
        // Groups by ship name so each vessel appears once (not twice
        // for each direction).
        // ============================================================
        public async Task<IActionResult> AccommodationPricing()
        {
            // Get all accommodation rows grouped by ship name.
            // Each group = one vessel with its 4 types.
            var accommodations = await _context.Accommodations
                .OrderBy(a => a.ShipName)
                .ThenBy(a => a.Type)
                .ToListAsync();

            return View(accommodations);
        }

        // ============================================================
        // ACCOMMODATION PRICING — POST
        // Saves updated Price for all accommodation rows.
        // Receives a flat list of updated values from the form.
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AccommodationPricing(List<Accommodation> accommodations)
        {
            // Loop through each submitted accommodation row and update it
            foreach (var item in accommodations)
            {
                var existing = await _context.Accommodations.FindAsync(item.Id);
                if (existing != null)
                {
                    // Only Price is editable — ShipName and Type never change
                    existing.Price = item.Price;
                }
            }

            // Log this admin action
            _context.ActivityLogs.Add(new ActivityLog
            {
                UserEmail = User.Identity.Name,
                Action = "Updated accommodation pricing"
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "Accommodation prices updated successfully!";
            return RedirectToAction(nameof(AccommodationPricing));
        }

        // ============================================================
        // MANAGE PORTS — GET
        // ============================================================
        public async Task<IActionResult> ManagePorts()
        {
            var ports = await _context.Ports.OrderBy(p => p.Name).ToListAsync();

            ViewBag.AllShips = await _context.Ships.ToListAsync();

            ViewBag.BookingCounts = await _context.Bookings
                .GroupBy(b => b.ShipName)
                .ToDictionaryAsync(g => g.Key ?? "", g => g.Count());

            return View(ports);
        }

        // ============================================================
        // ADD PORT — POST
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPort(string portName)
        {
            if (string.IsNullOrWhiteSpace(portName))
            {
                TempData["ErrorMessage"] = "Port name cannot be empty.";
                return RedirectToAction(nameof(ManagePorts));
            }

            portName = portName.Trim();

            bool exists = await _context.Ports
                .AnyAsync(p => p.Name.ToLower() == portName.ToLower());

            if (exists)
            {
                TempData["ErrorMessage"] = $"Port \"{portName}\" already exists.";
                return RedirectToAction(nameof(ManagePorts));
            }

            _context.Ports.Add(new Port { Name = portName, DateAdded = DateTime.Now });

            _context.ActivityLogs.Add(new ActivityLog
            {
                UserEmail = User.Identity.Name,
                Action = $"Added new port: {portName}"
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Port \"{portName}\" added successfully!";
            return RedirectToAction(nameof(ManagePorts));
        }

        // ============================================================
        // DELETE PORT — POST (Safe or Force)
        // ============================================================
        private async Task<(Port port, List<Ship> affectedShips)> GetPortAndShipsAsync(int id)
        {
            var port = await _context.Ports.FindAsync(id);
            if (port == null) return (null, null);

            // Split route by comma or space to avoid substring matches
            var affectedShips = (await _context.Ships
       .Where(s => s.Route != null) // DB filter
       .ToListAsync())               // materialize in memory
       .Where(s => s.Route.Split(',').Select(r => r.Trim()).Contains(port.Name))
       .ToList();

            return (port, affectedShips);
        }

        private async Task DeleteShipsAndAccommodationsAsync(List<Ship> ships)
        {
            if (!ships.Any()) return;

            foreach (var ship in ships)
            {
                if (!string.IsNullOrEmpty(ship.Image))
                {
                    var imgPath = Path.Combine(_env.WebRootPath, "image", ship.Image);
                    if (System.IO.File.Exists(imgPath))
                        System.IO.File.Delete(imgPath);
                }
            }

            var shipNames = ships.Select(s => s.Name).Distinct().ToList();
            var accToDelete = _context.Accommodations.Where(a => shipNames.Contains(a.ShipName));
            _context.Accommodations.RemoveRange(accToDelete);

            _context.Ships.RemoveRange(ships);
        }

        // ============================================================
        // DELETE PORT — POST (Step 1: Safe)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePort(int id)
        {
            var (port, affectedShips) = await GetPortAndShipsAsync(id);
            if (port == null)
            {
                TempData["ErrorMessage"] = "Port not found.";
                return RedirectToAction(nameof(ManagePorts));
            }

            var bookingsCount = await _context.Bookings
                .CountAsync(b => affectedShips.Select(s => s.Name).Contains(b.ShipName));

            if (bookingsCount > 0)
            {
                // Warn admin before deletion
                TempData["WarnPortId"] = id;
                TempData["WarnPortName"] = port.Name;
                TempData["WarnBookings"] = bookingsCount;
                TempData["WarnShips"] = string.Join(", ", affectedShips.Select(s => s.Name));
                return RedirectToAction(nameof(ManagePorts));
            }

            // Safe to delete
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await DeleteShipsAndAccommodationsAsync(affectedShips);
                _context.Ports.Remove(port);

                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserEmail = User.Identity.Name,
                    Action = $"Deleted port: {port.Name} (removed {affectedShips.Count} ship(s))"
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = $"Port \"{port.Name}\" deleted and {affectedShips.Count} ship(s) removed.";
            }
            catch
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Error occurred while deleting port.";
            }

            return RedirectToAction(nameof(ManagePorts));
        }

        // ============================================================
        // FORCE DELETE PORT — POST (Step 2: Admin Confirmed Warning)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForceDeletePort(int id)
        {
            var (port, affectedShips) = await GetPortAndShipsAsync(id);
            if (port == null)
            {
                TempData["ErrorMessage"] = "Port not found.";
                return RedirectToAction(nameof(ManagePorts));
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await DeleteShipsAndAccommodationsAsync(affectedShips);
                _context.Ports.Remove(port);

                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserEmail = User.Identity.Name,
                    Action = $"Force-deleted port: {port.Name} (removed {affectedShips.Count} ship(s), bookings kept)"
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = $"Port \"{port.Name}\" deleted. {affectedShips.Count} ship(s) removed. Booking records kept.";
            }
            catch
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Error occurred while force-deleting port.";
            }

            return RedirectToAction(nameof(ManagePorts));
        }

        // ============================================================
        // USER BOOKINGS — all bookings for a specific user
        // ============================================================
        public async Task<IActionResult> UserBookings(int id)
        {
            var bookings = await _context.Bookings
                .Where(b => b.UserId == id)
                .Include(b => b.User)
                .ToListAsync();
            return View(bookings);
        }

        // ============================================================
        // EDIT USER — GET
        // ============================================================
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            if (currentUserRole == "Staff" && user.Role == "Admin")
                return Forbid();

            return View(user);
        }

        // ============================================================
        // EDIT USER — POST
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> Edit(User model)
        {
            var user = await _context.Users.FindAsync(model.Id);
            if (user == null) return NotFound();

            var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            if (currentUserRole == "Staff" && user.Role == "Admin")
                return Forbid();

            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.Email = model.Email;

            // Only Admins can change role or active status
            if (currentUserRole == "Admin")
            {
                user.IsActive = model.IsActive;
                user.Role = model.Role;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Users");
        }

        // ============================================================
        // CREATE USER — GET
        // ============================================================
        public IActionResult Create() => View();

        // ============================================================
        // CREATE USER — POST
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> Create(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var hasher = new PasswordHasher<User>();

                var user = new User
                {
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    Role = model.Role,
                    IsActive = true,
                    DateCreated = DateTime.Now
                };

                if (model.Role == "Staff")
                {
                    user.Department = model.Department;
                    user.Position = model.Position;
                }

                user.PasswordHash = hasher.HashPassword(user, model.Password);
                _context.Users.Add(user);

                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserEmail = User.Identity.Name,
                    Action = $"Admin created new user: {user.Email}"
                });

                await _context.SaveChangesAsync();
                TempData["Success"] = "User created successfully.";
                return RedirectToAction("Users");
            }

            return View(model);
        }

        // ============================================================
        // CLEAR LOGS
        // ============================================================
        public async Task<IActionResult> ClearLogs()
        {
            _context.ActivityLogs.RemoveRange(_context.ActivityLogs);
            await _context.SaveChangesAsync();
            return RedirectToAction("ActivityLogs");
        }

        // ============================================================
        // REPORTS
        // ============================================================
        public async Task<IActionResult> Reports(DateTime? startDate, DateTime? endDate, string reportType)
        {
            var query = _context.Bookings
                .Include(b => b.User)
                .AsQueryable();

            // ✅ DATE RANGE FILTER (PRIORITY)
            if (startDate.HasValue)
            {
                query = query.Where(b => b.TravelDate >= startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                var end = endDate.Value.Date.AddDays(1).AddTicks(-1); // include whole day
                query = query.Where(b => b.TravelDate <= end);
            }

            // ✅ ONLY APPLY WEEKLY/MONTHLY IF NO CUSTOM RANGE
            if (!startDate.HasValue && !endDate.HasValue)
            {
                if (reportType == "weekly")
                {
                    var startOfWeek = DateTime.Now.AddDays(-(int)DateTime.Now.DayOfWeek);
                    query = query.Where(b => b.TravelDate >= startOfWeek);
                }
                else if (reportType == "monthly")
                {
                    query = query.Where(b =>
                        b.TravelDate.Month == DateTime.Now.Month &&
                        b.TravelDate.Year == DateTime.Now.Year);
                }
            }

            var bookings = await query.ToListAsync();
            // Change this line in your Controller:
            ViewBag.TotalBookingsAll = bookings.Count(b => b.Status != "Cancelled");

            // Optional: If you want Revenue to reflect only active bookings too:
            ViewBag.TotalSales = bookings.Where(b => b.Status != "Cancelled").Sum(b => b.Price);

            // ✅ SUMMARY (BASED ON FILTERED DATA)
            ViewBag.TotalSales = bookings.Sum(b => b.Price);
            ViewBag.TotalBooked = bookings.Count(b => b.Status == "Booked");
            ViewBag.TotalCancelled = bookings.Count(b => b.Status == "Cancelled");
            ViewBag.TotalRescheduled = bookings.Count(b => b.Status == "Rescheduled");

            return View(bookings);
        }

        // ============================================================
        // VIEW BOOKING — partial view for booking details modal
        // ============================================================
        public async Task<IActionResult> ViewBooking(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null) return NotFound();

            if (!string.IsNullOrEmpty(booking.PassengersJson))
            {
                booking.Passengers = System.Text.Json.JsonSerializer
                    .Deserialize<List<PassengerDetail>>(booking.PassengersJson)
                    ?? new List<PassengerDetail>();
            }
            else
            {
                booking.Passengers = new List<PassengerDetail>();
            }

            return PartialView("_BookingDetailsPartial", booking);
        }
    }
}

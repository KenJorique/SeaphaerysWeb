using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Niezken.Data;
using Niezken.Models;
using System.Text.Json;

namespace Niezken.Controllers
{
    public class BookingController : Controller
    {
        private readonly AppDbContext _context;

        public BookingController(AppDbContext context)
        {
            _context = context;
        }

        // ============================================================
        // STEP 1 — GET: Show the ship search form
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> BookNow(string origin = null, string destination = null, string from = null)
        {
            var ships = await _context.Ships.ToListAsync();

            // Build port list from existing ship routes
            var ports = ships
                .SelectMany(s => s.Route.Split(" to ", StringSplitOptions.TrimEntries))
                .Distinct()
                .OrderBy(p => p)
                .ToList();

            ViewBag.Ports = ports;
            ViewBag.From = from ?? "";

            var model = new BookSearchViewModel
            {
                Origin = origin ?? "",
                Destination = destination ?? ""
            };

            return View(model);
        }

        // ============================================================
        // STEP 1 — POST: Search for ships matching the route
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> BookNow(BookSearchViewModel model)
        {
            var allShips = await _context.Ships.ToListAsync();
            var ports = allShips
                .SelectMany(s => s.Route.Split(" to ", StringSplitOptions.TrimEntries))
                .Distinct()
                .OrderBy(p => p)
                .ToList();
            ViewBag.Ports = ports;

            if (!ModelState.IsValid)
                return View(model);

            // Origin and destination cannot be the same
            if (model.Origin == model.Destination)
            {
                ModelState.AddModelError("", "Origin and destination cannot be the same.");
                return View(model);
            }

            // Travel date must be at least 1 day ahead
            if (model.TravelDate.Date <= DateTime.Today)
            {
                ModelState.AddModelError("TravelDate", "Travel date must be at least 1 day in advance.");
                return View(model);
            }

            // Find ships whose route matches "Origin to Destination"
            string searchRoute = $"{model.Origin} to {model.Destination}";

            model.AvailableShips = await _context.Ships
                .Where(s => s.Route.ToLower() == searchRoute.ToLower())
                .ToListAsync();

            return View(model);
        }

        // ============================================================
        // STEP 2 — GET: Show the booking form for a chosen ship
        //
        // KEY CHANGE: We now load accommodation prices from the
        // Accommodations table and pass them to the view via
        // ViewBag.AccommodationPrices (a Dictionary<string, decimal>).
        //
        // The view uses these prices to:
        //   1. Show the price next to each accommodation card
        //   2. Calculate total = selected price × passenger count
        //   3. Store the final total in a hidden TotalPrice field
        // ============================================================
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> BookingForm(
            int shipId, string route, string price,
            DateTime travelDate, string from = null)
        {
            var ship = await _context.Ships.FindAsync(shipId);

            if (ship == null)
                return NotFound();

            // Load accommodation prices for this ship from the Accommodations table.
            // Keyed by type name (e.g. "Cabin" → 1500.00) for easy JS access.
            var accPrices = await _context.Accommodations
                .Where(a => a.ShipName == ship.Name)
                .ToDictionaryAsync(a => a.Type, a => a.Price);

            // Pass to view as a JSON-safe dictionary
            ViewBag.AccommodationPrices = accPrices;

            var model = new BookingFormViewModel
            {
                ShipId = ship.Id,
                ShipName = ship.Name,
                Route = route,
                Price = price, // kept for backward compat; actual price comes from accPrices
                TravelDate = travelDate,
                DepartureTime = ship.DepartureTime ?? "",
                PassengerCount = 1,
                Passengers = new List<PassengerDetail> { new PassengerDetail() }
            };

            ViewBag.From = from ?? "";

            return View(model);
        }

        // ============================================================
        // STEP 2 — POST: Save the booking
        //
        // KEY CHANGE: Price is now calculated as:
        //   total = accommodation price per person × passenger count
        //
        // The view calculates this in JS and stores it in the hidden
        // TotalPrice field. We read TotalPrice here instead of
        // using the old base ship price.
        // ============================================================
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> BookingForm(BookingFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Get the currently logged-in user
            var email = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
                return RedirectToAction("Login", "Home");

            // Serialize passenger details list to JSON for storage
            var passengersJson = JsonSerializer.Serialize(model.Passengers);

            // Look up the accommodation price per person from the Accommodations table.
            // This is the authoritative source — not the old ship price field.
            decimal pricePerPerson = 0;

            if (!string.IsNullOrEmpty(model.AccommodationType))
            {
                var acc = await _context.Accommodations
                    .FirstOrDefaultAsync(a =>
                        a.ShipName == model.ShipName &&
                        a.Type == model.AccommodationType);

                if (acc != null)
                    pricePerPerson = acc.Price;
            }

            // Total = price per person × number of passengers
            decimal totalPrice = pricePerPerson * model.PassengerCount;

            // Create and save the booking with the correct total price
            var booking = new Booking
            {
                ShipName = model.ShipName,
                Route = model.Route,
                Price = totalPrice,          // total for all passengers
                TravelDate = model.TravelDate,
                Status = "Booked",
                UserId = user.Id,
                AccommodationType = model.AccommodationType,
                PaymentMethod = model.PaymentMethod,
                DepartureTime = model.DepartureTime,
                ContactNumber = model.ContactNumber,
                PassengerCount = model.PassengerCount,
                TotalPassengers = model.PassengerCount,
                PassengersJson = passengersJson
            };

            _context.Bookings.Add(booking);

            // Log the booking activity
            _context.ActivityLogs.Add(new ActivityLog
            {
                UserEmail = user.Email,
                Action = $"User booked: {model.ShipName} ({model.Route}) on " +
                            $"{model.TravelDate:MMM dd yyyy} — {model.AccommodationType}, " +
                            $"{model.PassengerCount} pax, Total: ₱{totalPrice:N2}"
            });

            await _context.SaveChangesAsync();

            return RedirectToAction("Confirmation", new { id = booking.Id });
        }

        // ============================================================
        // STEP 3 — Booking Confirmation Page
        // ============================================================
        [Authorize]
        public async Task<IActionResult> Confirmation(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
                return NotFound();

            // Deserialize passenger details from JSON
            var passengers = new List<PassengerDetail>();
            if (!string.IsNullOrEmpty(booking.PassengersJson))
            {
                passengers = JsonSerializer.Deserialize<List<PassengerDetail>>(booking.PassengersJson)
                             ?? new List<PassengerDetail>();
            }

            ViewBag.Passengers = passengers;

            return View(booking);
        }

        // ============================================================
        // CANCEL — from passenger dashboard
        // ============================================================
        [Authorize]
        public async Task<IActionResult> Cancel(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);

            if (booking != null)
            {
                booking.Status = "Cancelled";

                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserEmail = User.Identity.Name,
                    Action = $"User cancelled booking for {booking.ShipName} ({booking.Route})"
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard", "User");
        }
    }
}
  
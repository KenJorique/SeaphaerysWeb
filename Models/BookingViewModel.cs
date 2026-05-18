using System.ComponentModel.DataAnnotations;

namespace Niezken.Models
{
    // ViewModel for passing search criteria from the "Book Now" form to search results
    public class BookSearchViewModel
    {
        [Required(ErrorMessage = "Please select an origin.")]
        public string? Origin { get; set; }
        // Departure port/location selected by the user

        [Required(ErrorMessage = "Please select a destination.")]
        public string? Destination { get; set; }
        // Arrival port/location selected by the user

        [Required(ErrorMessage = "Please select a travel date.")]
        public DateTime TravelDate { get; set; }
        // Desired date of travel

        // List of ships that match the search criteria
        public List<Ship> AvailableShips { get; set; } = new();
        // Populated after search query to show results
    }

    // ViewModel for filling out the actual booking form
    public class BookingFormViewModel
    {
        // --- Ship Info (passed from search results) ---
        public int ShipId { get; set; }
        // ID of the ship being booked

        public string? ShipName { get; set; }
        // Ship name, for display purposes

        public string? Route { get; set; }
        // Route description (e.g., "Cebu → Bohol") for display

        public string? Price { get; set; }
        // Price of the selected ship / trip, formatted as string for display

        public DateTime TravelDate { get; set; }
        // Selected travel date, carried over from search results

        public string? DepartureTime { get; set; }
        // Departure time of the selected ship/trip

        // --- Booking Details ---
        [Required(ErrorMessage = "Please select an accommodation type.")]
        public string? AccommodationType { get; set; }
        // e.g., Cabin, Deck, Suite

        [Required(ErrorMessage = "Please enter a contact number.")]
        [Phone(ErrorMessage = "Invalid phone number.")]
        public string? ContactNumber { get; set; }
        // Passenger or primary contact number for booking

        [Required(ErrorMessage = "Please enter number of passengers.")]
        [Range(1, 20, ErrorMessage = "Passengers must be between 1 and 20.")]
        public int PassengerCount { get; set; } = 1;
        // Total number of passengers in the booking

        public List<PassengerDetail> Passengers { get; set; } = new();
        // Detailed list of passengers (name, age, sex) for multi-passenger bookings

        [Required(ErrorMessage = "Please select a payment method.")]
        public string? PaymentMethod { get; set; }
        // Payment method selected by the user (e.g., Cash, Credit Card, GCash)
    }

    // Represents a single passenger’s information
    public class PassengerDetail
    {
        [Key]
        [Required(ErrorMessage = "Full name is required.")]
        public string? FullName { get; set; }
        // Passenger’s full name (used as key in ViewModel; not database PK)

        [Required(ErrorMessage = "Age is required.")]
        [Range(1, 120, ErrorMessage = "Please enter a valid age.")]
        public int Age { get; set; }
        // Passenger’s age (validated between 1–120)

        [Required(ErrorMessage = "Sex is required.")]
        public string? Sex { get; set; }
        // Passenger’s sex/gender
    }
}

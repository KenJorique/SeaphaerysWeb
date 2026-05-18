using System.ComponentModel.DataAnnotations;

namespace Niezken.Models
{
    public class Booking
    {
        
        public int Id { get; set; }
        // Primary key for the booking record in the database.

        public string? ShipName { get; set; }
        // Name of the ship for this booking. Stored here for quick reference, 
        // even if the Ship entity changes later.

        public string? Route { get; set; }
        // Human-readable route (e.g., "Cebu → Bohol"). Stored for easy display 
        // instead of always joining with the Routes table.

        public decimal Price { get; set; }
        // Total price of the booking.

        public DateTime TravelDate { get; set; }
        // Date of the booked trip.

        public string Status { get; set; } = "Booked";
        // Booking status: Booked, Cancelled, Rescheduled. Default is "Booked".

        public int UserId { get; set; }
        // Foreign key linking this booking to a user.

        public User? User { get; set; }
        // Navigation property to the User entity. Allows easy access to the 
        // passenger's details via EF Core.

        public string? AccommodationType { get; set; }
        // Type of accommodation selected (e.g., Cabin, Deck, Suite).

        public string? ContactNumber { get; set; }
        // Contact number for the booking (passenger or emergency).

        public int PassengerCount { get; set; } = 1;
        // Number of passengers included in this booking.

        public string? PaymentMethod { get; set; }
        // Payment method used (e.g., Cash, Credit Card, GCash).

        public int TotalPassengers { get; set; }
        // Optional total number of passengers for reference (may differ from PassengerCount).

        public string? DepartureTime { get; set; }
        // Departure time of the trip. Stored as string to simplify display (e.g., "08:30 AM").

        // JSON string storing each passenger's name, age, and sex
        // Example: [{"FullName":"Juan Dela Cruz","Age":25,"Sex":"Male"}, ...]
        public string? PassengersJson { get; set; }
        // Used for storing detailed passenger information in a structured but compact way.

        public List<PassengerDetail> Passengers { get; set; } = new();
        // Deserialized list of passengers for use in C# code. 
        // Typically parsed from PassengersJson for display or processing.
    }
}

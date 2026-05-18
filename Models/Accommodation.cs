namespace Niezken.Models
{
    // Represents accommodation options on a ship
    public class Accommodation
    {
        // Unique identifier for the accommodation
        public int Id { get; set; }

        // Name of the ship where the accommodation is located
        public string ShipName { get; set; }

        // Type of accommodation (e.g., "Suite", "Cabin", "Balcony")
        public string Type { get; set; }

        // Price of the accommodation; defaults to 0 if not set
        public decimal Price { get; set; } = 0;
    }
}

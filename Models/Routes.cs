namespace Niezken.Models
{
    // ============================
    // ROUTES ENTITY
    // Represents a route between two ports
    // ============================
    public class Routes
    {
        public int Id { get; set; }           // Primary key

        public string Origin { get; set; }    // Starting port

        public string Destination { get; set; } // Ending port

        public int Distance { get; set; }     // Distance in kilometers or nautical miles

        public int Duration { get; set; }     // Duration of the trip in minutes or hours
    }
}

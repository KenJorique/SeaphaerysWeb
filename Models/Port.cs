namespace Niezken.Models
{
    // Represents a port where ships can dock
    public class Port
    {
        // Unique identifier for the port
        public int Id { get; set; }

        // Name of the port
        public string Name { get; set; }

        // The date the port was added to the system; defaults to current date/time
        public DateTime DateAdded { get; set; } = DateTime.Now;
    }
}

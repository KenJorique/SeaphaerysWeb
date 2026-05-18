using System.ComponentModel.DataAnnotations.Schema;

namespace Niezken.Models
{
    // ============================
    // SHIP ENTITY
    // Represents a ship in the database
    // ============================
    public class Ship
    {
        public int Id { get; set; }           // Primary key

        public string? Name { get; set; }     // Name of the ship (nullable)

        public string? Route { get; set; }    // Route description (nullable)

        public decimal Price { get; set; }    // Price per booking (decimal for calculations)

        public string? Description { get; set; } // Optional description of the ship

        public string? Image { get; set; }    // Path or URL of the ship image

        public int RouteId { get; set; }      // Foreign key to the Routes table

        public string? DepartureTime { get; set; } // Optional string for departure time

        // Not stored in the database — used for uploading images via forms
        [NotMapped]
        public IFormFile? ImageFile { get; set; }
    }

}

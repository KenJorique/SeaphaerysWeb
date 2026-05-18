namespace Niezken.Models
{
    // ============================
    // SHIP VIEW MODEL
    // Used to display ship info in views without exposing full entity
    // ============================
    public class ShipViewModel
    {
        public int Id { get; set; }           // Unique identifier for the ship
        public string Name { get; set; }      // Ship name
        public string Route { get; set; }     // Route name or description
        public string Price { get; set; }     // Price as string (formatted for display)
        
    }
}

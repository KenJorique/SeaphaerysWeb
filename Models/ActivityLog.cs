using System.ComponentModel.DataAnnotations;
namespace Niezken.Models
{
    // Represents an activity performed by a user in the system
    public class ActivityLog
    {
        // Unique identifier for the activity log entry
        public int Id { get; set; }

        // Email of the user who performed the action
        public string UserEmail { get; set; }

        // Description of the action performed by the user
        public string Action { get; set; }

        // Date and time when the action was performed; defaults to the current date/time
        public DateTime Date { get; set; } = DateTime.Now;
    }
}

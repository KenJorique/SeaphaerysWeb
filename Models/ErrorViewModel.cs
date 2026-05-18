namespace Niezken.Models
{
    // ViewModel used to display error information in views
    public class ErrorViewModel
    {
        // Unique identifier for the current request (can be null)
        public string? RequestId { get; set; }

        // Indicates whether the RequestId should be displayed in the view
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}

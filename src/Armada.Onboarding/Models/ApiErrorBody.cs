namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Error body, as the Admiral's ApiErrorResponse.
    /// </summary>
    public class ApiErrorBody
    {
        /// <summary>
        /// Error name.
        /// </summary>
        public string Error { get; set; } = "BadRequest";

        /// <summary>
        /// Message.
        /// </summary>
        public string? Message { get; set; } = null;
    }
}

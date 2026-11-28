namespace Armada.Core.Models
{
    /// <summary>
    /// Runtime login section of the health check (ML-6.7). Counts only, never names or accounts, because the health route
    /// is unauthenticated. Signed-out, expired and expiring logins are a warning, never a failure: the server stays
    /// healthy and captains on other logins keep running. Not thread safe.
    /// </summary>
    public class RuntimeLoginHealth
    {
        /// <summary>
        /// "Ok" when every active login is usable, or "Warning" when at least one needs attention.
        /// </summary>
        public string Status { get; set; } = "Ok";

        /// <summary>
        /// Active logins across every tenant.
        /// </summary>
        public int Total { get; set; } = 0;

        /// <summary>
        /// Active logins that are signed out.
        /// </summary>
        public int SignedOut { get; set; } = 0;

        /// <summary>
        /// Active logins whose sign-in has expired.
        /// </summary>
        public int Expired { get; set; } = 0;

        /// <summary>
        /// Active signed-in logins that expire within <c>RuntimeLogins.ExpiryWarningDays</c>.
        /// </summary>
        public int Expiring { get; set; } = 0;

        /// <summary>
        /// Active logins whose host could not be reached.
        /// </summary>
        public int Unreachable { get; set; } = 0;

        /// <summary>
        /// Human-readable summary of what needs attention, or null when nothing does.
        /// </summary>
        public string? Message { get; set; } = null;
    }
}

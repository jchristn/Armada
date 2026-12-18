namespace Armada.Core.Models
{
    /// <summary>
    /// Proof that the person of a session is present: their password, or the secret their client registered at sign-in.
    /// </summary>
    public class ElevateRequest
    {
        /// <summary>
        /// The person's password.
        /// </summary>
        public string? Password { get; set; } = null;

        /// <summary>
        /// The secret the client registered when the session was opened.
        /// </summary>
        public string? ElevationSecret { get; set; } = null;
    }
}

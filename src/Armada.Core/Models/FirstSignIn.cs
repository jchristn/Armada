namespace Armada.Core.Models
{
    /// <summary>
    /// How the first person gets into an installation, shown once by the Admiral when it starts.
    /// </summary>
    public class FirstSignIn
    {
        /// <summary>
        /// Account.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// Generated password of a new installation, or null.
        /// </summary>
        public string? Password { get; set; } = null;

        /// <summary>
        /// One-time sign-in code of an upgraded installation that had the default password, or null.
        /// </summary>
        public string? Code { get; set; } = null;
    }
}

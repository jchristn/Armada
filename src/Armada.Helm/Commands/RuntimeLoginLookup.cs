namespace Armada.Helm.Commands
{
    using Armada.Core.Models;

    /// <summary>
    /// Outcome of finding a runtime login by ID or name.
    /// </summary>
    public class RuntimeLoginLookup
    {
        /// <summary>
        /// The login, or null when none matched.
        /// </summary>
        public RuntimeLogin? Login { get; set; } = null;

        /// <summary>
        /// Why no login was found, or null.
        /// </summary>
        public string? Error { get; set; } = null;
    }
}

namespace Armada.Helm.Commands
{
    using Armada.Core.Models;

    /// <summary>
    /// Outcome of turning the captain target options into a <see cref="CaptainTarget"/>.
    /// </summary>
    public class CaptainTargetBuildResult
    {
        /// <summary>
        /// The target, or null when no target option was given (default routing) or the options were invalid.
        /// </summary>
        public CaptainTarget? Target { get; set; } = null;

        /// <summary>
        /// Why the options were refused, or null when they were valid.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// Display name of the captain or login the target names, when one was resolved.
        /// </summary>
        public string? DisplayName { get; set; } = null;
    }
}

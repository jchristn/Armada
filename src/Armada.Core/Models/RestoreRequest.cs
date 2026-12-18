namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Bring a retired employee back. A person's act.
    /// </summary>
    public class RestoreRequest
    {
        /// <summary>
        /// Manager to return under; by default the one it had, when that one is active.
        /// </summary>
        public string? ManagerId { get; set; } = null;

        /// <summary>
        /// Person a root answers to; by default the caller.
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}

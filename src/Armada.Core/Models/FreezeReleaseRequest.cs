namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Why a freeze is released.
    /// </summary>
    public class FreezeReleaseRequest
    {
        /// <summary>
        /// Why, or null.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}

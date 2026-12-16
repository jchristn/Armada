namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// One tenant's current one-minute request window (1.8.0).
    /// </summary>
    public class TenantRequestWindow
    {
        /// <summary>When the window started, in UTC.</summary>
        public DateTime StartUtc { get; set; } = DateTime.MinValue;

        /// <summary>Requests counted in the window.</summary>
        public int Count { get; set; } = 0;
    }
}

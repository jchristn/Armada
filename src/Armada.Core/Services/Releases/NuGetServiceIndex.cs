namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// The service index of a NuGet v3 feed.
    /// </summary>
    internal sealed class NuGetServiceIndex
    {
        /// <summary>
        /// What the feed offers.
        /// </summary>
        public List<NuGetResource>? Resources { get; set; } = null;
    }
}

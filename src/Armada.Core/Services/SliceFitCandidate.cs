namespace Armada.Core.Services
{
    using Armada.Core.Models;

    /// <summary>
    /// A captain the fit check considers for a slice, with its model profile when it has one.
    /// </summary>
    public class SliceFitCandidate
    {
        /// <summary>
        /// The captain.
        /// </summary>
        public Captain Captain { get; set; } = new Captain();

        /// <summary>
        /// Its model profile, or null.
        /// </summary>
        public ModelProfile? Profile { get; set; } = null;
    }
}

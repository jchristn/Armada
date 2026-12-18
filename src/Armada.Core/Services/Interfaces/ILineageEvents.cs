namespace Armada.Core.Services.Interfaces
{
    using Armada.Core.Models;

    /// <summary>
    /// Told of every change to a lineage or a freeze, so clients can be.
    /// </summary>
    public interface ILineageEvents
    {
        /// <summary>
        /// A lineage changed.
        /// </summary>
        /// <param name="change">What changed.</param>
        void LineageChanged(LineageChange change);

        /// <summary>
        /// A freeze was placed or released.
        /// </summary>
        /// <param name="change">What changed.</param>
        void FreezeChanged(FreezeChange change);

        /// <summary>
        /// A guard tripped.
        /// </summary>
        /// <param name="trip">The trip.</param>
        void GuardTripped(GuardTripped trip);
    }
}

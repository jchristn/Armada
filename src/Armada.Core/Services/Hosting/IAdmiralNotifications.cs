namespace Armada.Core.Services.Hosting
{
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Outcomes the Admiral announces to the host (R17-3.1): a finished voyage, an applied tier-up, and a recorded
    /// concurrency event, for landing summaries, push notifications and live delivery. The Admiral logs and ignores
    /// exceptions from these members. Thread safety: implementations must be safe to call from any thread.
    /// </summary>
    public interface IAdmiralNotifications
    {
        /// <summary>
        /// Called once when a voyage completes (every mission done).
        /// </summary>
        /// <param name="voyage">The completed voyage.</param>
        /// <returns>Task.</returns>
        Task VoyageCompleteAsync(Voyage voyage);

        /// <summary>
        /// Called after a tier-up is applied and its <c>mission.tiered_up</c> event recorded.
        /// </summary>
        /// <param name="mission">The tiered-up mission.</param>
        /// <param name="captain">The captain it moved to, or null.</param>
        void MissionTieredUp(Mission mission, Captain? captain);

        /// <summary>
        /// Called after a <c>concurrency.limit_exceeded</c> event is recorded.
        /// </summary>
        /// <param name="evt">The event.</param>
        void ConcurrencyEventRecorded(ArmadaEvent evt);

        /// <summary>
        /// Called after a stage overran its time and its event was recorded (R17-4.5): rerouted, tiered up, held for a
        /// person, failed, or only warned. The default does nothing.
        /// </summary>
        /// <param name="mission">The stage.</param>
        /// <param name="title">Short title, for example "Stage rerouted".</param>
        /// <param name="body">One sentence with the reason.</param>
        void StageTimeOverrun(Mission mission, ServerMessage title, ServerMessage body)
        {
        }
    }
}

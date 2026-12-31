namespace Armada.Tui.Ask
{
    using System.Collections.Generic;

    /// <summary>
    /// The Dispatch quick-action form's values (the dashboard's <c>DispatchDraft</c>).
    /// </summary>
    public class AskDispatchDraft
    {
        #region Public-Members

        /// <summary>
        /// Vessel id.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Voyage title (optional; defaults to the first mission title).
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Pipeline id (optional; empty uses the vessel default).
        /// </summary>
        public string PipelineId { get; set; } = "";

        /// <summary>
        /// The employee that does every mission (emp_ prefix), instead of a pipeline; empty for whoever holds the duty.
        /// </summary>
        public string Employee { get; set; } = "";

        /// <summary>
        /// The duty of every mission, instead of a pipeline, or null for the employee's default one.
        /// </summary>
        public Armada.Core.Enums.DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Captain target for every mission (null keeps default routing and sends no <c>captainTarget</c>).
        /// </summary>
        public Armada.Core.Models.CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Missions. Never null.
        /// </summary>
        public List<AskDispatchMissionDraft> Missions { get; set; } = new List<AskDispatchMissionDraft> { new AskDispatchMissionDraft() };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AskDispatchDraft()
        {
        }

        #endregion
    }
}

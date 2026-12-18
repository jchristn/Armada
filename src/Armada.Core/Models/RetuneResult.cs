namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What a retune did.
    /// </summary>
    public class RetuneResult
    {
        /// <summary>
        /// The checks, the diff and the effect.
        /// </summary>
        public RetunePreview Preview { get; set; } = new RetunePreview();

        /// <summary>
        /// The employee after the change.
        /// </summary>
        public Employee? Employee { get; set; } = null;

        /// <summary>
        /// The revision written: active, or a draft under trial.
        /// </summary>
        public EmployeeRevision? Revision { get; set; } = null;

        /// <summary>
        /// The trial or shadow run started, if any.
        /// </summary>
        public RetuneTrial? Trial { get; set; } = null;

        /// <summary>
        /// The project profile written, when the change was aimed at a vessel or fleet.
        /// </summary>
        public ProjectProfile? ProjectProfile { get; set; } = null;

        /// <summary>
        /// The request filed in Needs You, when the change became one.
        /// </summary>
        public string? ProposalId { get; set; } = null;
    }
}

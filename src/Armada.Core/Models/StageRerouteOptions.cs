namespace Armada.Core.Models
{
    /// <summary>
    /// Where an overrunning stage could go (R17-4.5), from its captain target and employee priorities.
    /// </summary>
    public sealed class StageRerouteOptions
    {
        #region Public-Members

        /// <summary>Whether the stage is strictly pinned to its captain.</summary>
        public bool Strict { get; set; } = false;

        /// <summary>Whether another captain, not excluded, could take the stage.</summary>
        public bool AlternativeEligible { get; set; } = false;

        /// <summary>The first eligible alternative's name, for the event, or null.</summary>
        public string? AlternativeCaptainName { get; set; } = null;

        #endregion
    }
}

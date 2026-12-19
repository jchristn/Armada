namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a revert undoes one step of a manifest apply.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ManifestInverseKindEnum
    {
        /// <summary>
        /// Nothing to undo.
        /// </summary>
        None,

        /// <summary>
        /// Retire the employee the apply hired.
        /// </summary>
        Retire,

        /// <summary>
        /// Make the definition that was active before the apply the active one again.
        /// </summary>
        Rollback,

        /// <summary>
        /// Bring back an employee the apply retired.
        /// </summary>
        Restore,

        /// <summary>
        /// Put the employee back under the manager it had.
        /// </summary>
        Move,

        /// <summary>
        /// Revoke the authority item the apply granted.
        /// </summary>
        Revoke,

        /// <summary>
        /// Put back the text the prompt template had.
        /// </summary>
        RestoreTemplate,

        /// <summary>
        /// Attach the skills the employee had before.
        /// </summary>
        RestoreSkills,

        /// <summary>
        /// Write back what was over the employee's Agent Card before.
        /// </summary>
        RestoreCard,

        /// <summary>
        /// Remove the team connection the apply made.
        /// </summary>
        Disconnect,

        /// <summary>
        /// Pause a standing order the apply set.
        /// </summary>
        PauseStandingOrder,

        /// <summary>
        /// Put back a standing order as it was.
        /// </summary>
        RestoreStandingOrder,

        /// <summary>
        /// Put back an envelope as it was.
        /// </summary>
        RestoreEnvelope
    }
}

namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a guard does when it trips.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum GuardActionEnum
    {
        /// <summary>
        /// Refuses the act. It may be tried again when the count allows it.
        /// </summary>
        Refuse,

        /// <summary>
        /// Freezes everything under the root and asks a person.
        /// </summary>
        FreezeLineage,

        /// <summary>
        /// Freezes the organization and asks a person.
        /// </summary>
        FreezeOrganization,

        /// <summary>
        /// Let it happen only when a person approves it: the act is refused and filed as a request (a hire request, a retune
        /// proposal) that a person approves, edits or denies.
        /// </summary>
        RequestApproval,

        /// <summary>
        /// Does not do it this time, and counts that it was skipped.
        /// </summary>
        Skip,

        /// <summary>
        /// Stops the rounds, or passes the matter up, and asks whoever decides.
        /// </summary>
        Escalate,

        /// <summary>
        /// Ends the act that ran too long or too far.
        /// </summary>
        Stop,

        /// <summary>
        /// Holds the thread between the two employees and asks their common manager.
        /// </summary>
        FreezeThread,

        /// <summary>
        /// Closes the thread and asks the common manager.
        /// </summary>
        CloseThread,

        /// <summary>
        /// Gives back the one that is open already instead of making another.
        /// </summary>
        ReturnOpen,

        /// <summary>
        /// Freezes the scope that the limit was set on and asks a person.
        /// </summary>
        FreezeScope,

        /// <summary>
        /// Puts a notice in Needs You and lets work go on.
        /// </summary>
        Warn
    }
}

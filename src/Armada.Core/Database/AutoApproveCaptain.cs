namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// A captain whose options hold the auto-approve switch of 1.x, and what it becomes.
    /// </summary>
    internal sealed class AutoApproveCaptain
    {
        /// <summary>
        /// Captain.
        /// </summary>
        internal string CaptainId { get; init; } = "";

        /// <summary>
        /// The policy it gets, or null when it has one already or the switch held no value.
        /// </summary>
        internal CliPermissionPolicyEnum? Policy { get; init; } = null;

        /// <summary>
        /// Its other options, or null when none are left.
        /// </summary>
        internal string? OptionsJson { get; init; } = null;
    }
}

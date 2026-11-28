namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// How many runtime logins one harness has, and how many of them are signed in, for the summary route. Not thread
    /// safe.
    /// </summary>
    public class RuntimeLoginRuntimeCount
    {
        /// <summary>
        /// Harness.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// Logins for this harness.
        /// </summary>
        public int Count { get; set; } = 0;

        /// <summary>
        /// Those whose status is SignedIn.
        /// </summary>
        public int SignedIn { get; set; } = 0;
    }
}

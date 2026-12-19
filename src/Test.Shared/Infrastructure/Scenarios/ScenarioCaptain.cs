namespace Test.Shared.Infrastructure.Scenarios
{
    using Armada.Core.Enums;

    /// <summary>
    /// A captain of a scenario.
    /// </summary>
    public sealed class ScenarioCaptain
    {
        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Runtime.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// Its runtime login, by name.
        /// </summary>
        public string? Login { get; set; } = null;
    }
}

namespace Armada.Server.Mcp
{
    using Armada.Core.Enums;

    /// <summary>
    /// Arguments of the runtime login MCP tools (get, create, update, delete, verify, sign-in, discover). Each tool reads
    /// the fields it documents; an omitted field on update keeps the stored value. Not thread safe.
    /// </summary>
    public class RuntimeLoginToolArgs
    {
        /// <summary>
        /// Runtime login id (rlg_ prefix).
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// Display name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Harness runtime.
        /// </summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>
        /// Harbor that hosts the login, or empty for the Admiral host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Authentication mode.
        /// </summary>
        public RuntimeLoginModeEnum? Mode { get; set; } = null;

        /// <summary>
        /// Config directory on the host.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// Write-only API key.
        /// </summary>
        public string? ApiKey { get; set; } = null;

        /// <summary>
        /// Concurrency cap, 1 to 64 (0 on update clears it).
        /// </summary>
        public int? MaxConcurrentMissions { get; set; } = null;

        /// <summary>
        /// Operator notes.
        /// </summary>
        public string? Notes { get; set; } = null;

        /// <summary>
        /// Whether the login accepts new missions.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Delete: login that takes over the bound captains.
        /// </summary>
        public string? ReplacementLoginId { get; set; } = null;

        /// <summary>
        /// Delete: unbind the bound captains instead.
        /// </summary>
        public bool? Unbind { get; set; } = null;

        /// <summary>
        /// Build the shared create or update request.
        /// </summary>
        /// <returns>The request.</returns>
        public RuntimeLoginRequest ToRequest()
        {
            return new RuntimeLoginRequest
            {
                Name = Name,
                Runtime = Runtime,
                HarborId = HarborId,
                Mode = Mode,
                ConfigDirectory = ConfigDirectory,
                ApiKey = ApiKey,
                MaxConcurrentMissions = MaxConcurrentMissions,
                Notes = Notes,
                Active = Active
            };
        }
    }
}

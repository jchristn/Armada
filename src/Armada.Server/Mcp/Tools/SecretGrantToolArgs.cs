namespace Armada.Server.Mcp.Tools
{
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the secret grant tools.
    /// </summary>
    internal sealed class SecretGrantToolArgs : SecretGrantRequest
    {
        /// <summary>
        /// Employee by id or name.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Tool server by id or name.
        /// </summary>
        public string? ToolServerId { get; set; } = null;

        /// <summary>
        /// Grant (sgr_) to revoke.
        /// </summary>
        public string? GrantId { get; set; } = null;
    }
}

namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A tool server given to an employee under UseToolServer (AG-6.10). Each run of the employee gets the server in its MCP
    /// configuration, where the run's harness and host can take it.
    /// </summary>
    public class EmployeeToolGrant
    {

        /// <summary>
        /// Most tool servers one employee may be given.
        /// </summary>
        public const int MaxPerEmployee = 64;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The employee.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// The server.
        /// </summary>
        public string ToolServerId { get; set; } = "";

        /// <summary>
        /// The server's name, filled when read.
        /// </summary>
        public string? ToolServerName { get; set; } = null;

        /// <summary>
        /// The server's effect class, filled when read.
        /// </summary>
        public ToolServerEffectClassEnum? EffectClass { get; set; } = null;

        /// <summary>
        /// The person who granted it.
        /// </summary>
        public string? GrantedByUserId { get; set; } = null;

        /// <summary>
        /// When.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}

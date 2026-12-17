namespace Armada.Core.Database
{
    using Armada.Core.Models;

    /// <summary>
    /// A stored persona and the employee it becomes in the upgrade to 2.0 (AG-1.5).
    /// </summary>
    internal sealed class LegacyPersona
    {
        /// <summary>
        /// Id of the persona.
        /// </summary>
        internal string PersonaId { get; init; } = "";

        /// <summary>
        /// Tenant of the persona, null for a persona without one.
        /// </summary>
        internal string? TenantId { get; init; } = null;

        /// <summary>
        /// Name of the persona, by which rows refer to it.
        /// </summary>
        internal string Name { get; init; } = "";

        /// <summary>
        /// The employee, with its final id, name, tenant and status.
        /// </summary>
        internal Employee Employee { get; init; } = new Employee();

        /// <summary>
        /// Whether this is the built-in persona of the default tenant as another tenant saw it: its name, description and
        /// prompt, without its routing, which 1.x never applied outside the persona's own tenant.
        /// </summary>
        internal bool Copied { get; init; } = false;

        /// <summary>
        /// Whether the employee is already stored.
        /// </summary>
        internal bool Stored { get; set; } = false;

        /// <summary>
        /// Whether the persona stands for an employee of the same name that something other than the upgrade created. Its
        /// definition is its own and is neither changed nor compared.
        /// </summary>
        internal bool Adopted { get; set; } = false;
    }
}

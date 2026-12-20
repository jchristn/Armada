namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whose proposals a standing approval answers.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StandingApprovalScopeEnum
    {
        /// <summary>Every employee of the tenant, and proposals that name no employee.</summary>
        Tenant,

        /// <summary>One employee and every employee below it (the same reach as a freeze of a subtree).</summary>
        Team,

        /// <summary>One employee.</summary>
        Employee
    }
}

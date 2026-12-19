namespace Armada.Core.Services.Organization
{
    using System.Collections.Generic;

    /// <summary>
    /// The field names of each object of an organization manifest, as the file writes them. The reader, the writer and the
    /// published JSON Schema use these names, and a test holds the schema to them.
    /// </summary>
    public static class ManifestFields
    {
        /// <summary>
        /// Fields of the document.
        /// </summary>
        public static readonly IReadOnlyList<string> Document = new[] { "apiVersion", "kind", "name", "description", "employees", "teamConnections" };

        /// <summary>
        /// Fields of an employee.
        /// </summary>
        public static readonly IReadOnlyList<string> Employee = new[]
        {
            "name", "handle", "template", "title", "description", "executive", "manager", "shared", "retired", "duties", "promptTemplate", "instructions",
            "skills", "routing", "card", "authority"
        };

        /// <summary>
        /// Fields of the routing of an employee.
        /// </summary>
        public static readonly IReadOnlyList<string> Routing = new[]
        {
            "defaultCaptain", "selectionStrategy", "priorityAvailability", "priorityExhaustion", "captainPriorities", "ladder", "firstResponseTimeoutMs",
            "stageBudgetMinutes", "overrunAction"
        };

        /// <summary>
        /// Fields of a row of captain priorities or of the ladder.
        /// </summary>
        public static readonly IReadOnlyList<string> Matcher = new[] { "captain", "login", "runtime", "model", "endpoint", "minimumTier" };

        /// <summary>
        /// Fields of an authority request.
        /// </summary>
        public static readonly IReadOnlyList<string> Authority = new[] { "kind", "scopes", "delegable", "parallelLimit", "headcountLimit", "depthLimit", "retuneLimit", "retunePeriodHours", "trialRequired", "afterUntrusted", "ratePerHour", "reason" };

        /// <summary>
        /// Fields of a scope of an authority request.
        /// </summary>
        public static readonly IReadOnlyList<string> Scope = new[] { "kind", "value" };

        /// <summary>
        /// Fields of a team connection.
        /// </summary>
        public static readonly IReadOnlyList<string> TeamConnection = new[] { "between", "reason" };

        /// <summary>
        /// Fields that later releases add to an employee, with the item that brings each. This Admiral refuses them by name.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Later = new Dictionary<string, string>
        {
            { "standingOrders", "standing orders (AG-5.1)" },
            { "envelope", "envelopes (AG-6.1)" }
        };
    }
}

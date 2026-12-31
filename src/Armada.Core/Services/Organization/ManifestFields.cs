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
            "skills", "routing", "card", "authority", "standingOrders", "envelope"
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
        /// Of a standing order. The title is the key an apply matches the employee's orders by.
        /// </summary>
        public static readonly IReadOnlyList<string> StandingOrder = new[]
        {
            "title", "objective", "healthy", "mayDo", "escalateTo", "schedule", "minIntervalMinutes", "maxIntervalMinutes", "cronExpression", "timeZone",
            "action", "vessel", "pipeline", "workEmployee", "workDuty", "instructions", "catchUp", "state"
        };

        /// <summary>
        /// Of an envelope. The duty and tier are the key an apply matches the employee's envelopes by.
        /// </summary>
        public static readonly IReadOnlyList<string> Envelope = new[] { "duty", "tier", "maxFiles", "maxSteps", "maxContextTokens", "capabilities", "reason" };
    }
}

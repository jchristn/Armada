namespace Armada.Harbor
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Tabs of the Status window.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StatusTabEnum
    {
        /// <summary>
        /// This Harbor and its link, the Admiral's health and workload, and data directory disk usage.
        /// </summary>
        Overview,

        /// <summary>
        /// This Harbor's charts from the Admiral: jobs over time, slot usage, link health and round trip, launch speed,
        /// and token usage, over the last hour, 24 hours, or 7 days.
        /// </summary>
        Activity,

        /// <summary>
        /// Seats, tokens and launch speed by employee on this Harbor, over the last hour, 24 hours, or 7 days.
        /// </summary>
        Employees,

        /// <summary>
        /// This computer's harness logins: status and account per harness, with Sign in, Verify and Adopt.
        /// </summary>
        Logins,

        /// <summary>
        /// The secrets that live only on this computer: enter, replace, remove and show their values.
        /// </summary>
        Secrets,

        /// <summary>
        /// The tools this computer builds and publishes with, and whether it is kept for publishing.
        /// </summary>
        Toolchains,

        /// <summary>
        /// Harbor's log, the logs of jobs run on this computer, and the Admiral's logs when it is on this computer.
        /// </summary>
        Logs
    }
}

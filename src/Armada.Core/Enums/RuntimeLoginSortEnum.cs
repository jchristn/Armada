namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Field a runtime login page is ordered by. The direction comes from the enumeration query's order
    /// (CreatedAscending is ascending, CreatedDescending descending), and the id breaks ties so pages never overlap.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginSortEnum
    {
        /// <summary>Creation time (the default).</summary>
        CreatedUtc,
        /// <summary>Display name.</summary>
        Name,
        /// <summary>When a check of the login last completed (signed in, signed out or expired).</summary>
        LastVerifiedUtc,
        /// <summary>
        /// When the sign-in expires (<c>LoginExpiresUtc</c>). Logins with no known expiry come last in both directions.
        /// </summary>
        LoginExpiresUtc,
        /// <summary>
        /// Percent used of the login's binding plan window: the higher of its five-hour and weekly used percent, from the
        /// same usage summary <c>includeUsage</c> returns. Logins with no usable observation (nothing captured, or an
        /// API-key login without plan windows) come last in both directions. The Admiral computes it over every login
        /// that matches the filters before paging, so pages are stable; storage alone orders such a page by creation time.
        /// </summary>
        Usage
    }
}

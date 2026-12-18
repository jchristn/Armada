namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the authority tools.
    /// </summary>
    public class AuthorityToolArgs : AuthorityGrantRequest
    {
        /// <summary>
        /// Employee id (emp_ prefix).
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Authority item id (aui_ prefix).
        /// </summary>
        public string? ItemId { get; set; } = null;

        /// <summary>
        /// Starting point of an executive that does not exist yet.
        /// </summary>
        public ExecutiveStartingPointEnum? StartingPoint { get; set; } = null;

        /// <summary>
        /// Fleets and vessels an executive that does not exist yet may work on.
        /// </summary>
        public List<AuthorityScope> Reach { get; set; } = new List<AuthorityScope>();

        /// <summary>
        /// Tool to judge.
        /// </summary>
        public string? Tool { get; set; } = null;

        /// <summary>
        /// Arguments of the tool to judge.
        /// </summary>
        public JsonElement? Arguments { get; set; } = null;

        /// <summary>
        /// Items to judge as if they were granted.
        /// </summary>
        public List<AuthorityGrantRequest> Drafts { get; set; } = new List<AuthorityGrantRequest>();

        /// <summary>
        /// Request to take on (aap_ prefix).
        /// </summary>
        public string? ProposalId { get; set; } = null;

        /// <summary>
        /// Requests to pass over.
        /// </summary>
        public int? Skip { get; set; } = null;

        /// <summary>
        /// Size of a page.
        /// </summary>
        public int? MaxResults { get; set; } = null;

        /// <summary>
        /// Token of the next page of team requests, from the page before.
        /// </summary>
        [JsonPropertyName("continuationToken")]
        public string? ContinuationToken { get; set; } = null;
    }
}

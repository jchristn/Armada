namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Publishing;
    using Armada.Server.Publishing;

    /// <summary>
    /// MCP tools of dependent updates, outward posts and release workflows (AG-8.26). None returns a secret value.
    /// </summary>
    public static class McpPublishingTools
    {
        #region Private-Members

        private const string _Unavailable = "Publishing is not available on this Admiral.";

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private static readonly object _ReleaseId = new { type = "string", description = "Release ID (rel_ prefix)" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="access">What a caller may see and do, or null when this Admiral has none: each tool then answers unavailable.</param>
        /// <exception cref="ArgumentNullException">Thrown when register is null.</exception>
        public static void Register(RegisterToolDelegate register, PublishingAccess? access)
        {
            ArgumentNullException.ThrowIfNull(register);

            register(OutwardPostService.Tool,
                "Post where outsiders read, on the vessel's GitHub repository: a comment on an issue or pull request, the notes of a release whose tag exists, or a reply in a discussion. Needs PostOutward authority for the channel, such as github:owner/repo/issues. A run that has read text from outside asks a person first unless that authority allows it. The text is redacted, recorded and counted against a rate per channel, and ends with a line that says an agent wrote it. State says Posted, Failed or Unconfirmed; look before sending an Unconfirmed one again. Never returns a secret value.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        kind = new { type = "string", @enum = Enum.GetNames<OutwardPostKindEnum>(), description = "What it is" },
                        vesselId = new { type = "string", description = "Vessel ID (vsl_ prefix) whose repository it goes to" },
                        target = new { type = "string", description = "Number of the issue, pull request or discussion, or the tag of the release" },
                        text = new { type = "string", maxLength = OutwardPostService.MaxTextLength, description = "Markdown" },
                        releaseId = new { type = "string", description = "Release ID (rel_ prefix) it is made for, when it is" }
                    },
                    required = new[] { "kind", "vesselId", "target", "text" }
                },
                args => RunAsync(access, async a => Answer(await a.SendAsync(McpToolHelpers.ResolveCallerContext(), Read<OutwardPostRequest>(args), McpToolHelpers.CallToken).ConfigureAwait(false))));

            register("open_dependent_updates",
                "Open the updates of the repositories that use what a shipped release published: in dependency order, in batches, all counted on one lineage root. Repositories that need each other, and those whose pipeline publishes, are left for a person. No update releases its repository. A release has one propagation, so calling again returns it. Never returns a secret value.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        releaseId = _ReleaseId,
                        packages = new { type = "array", items = new { type = "string" }, maxItems = CollectionLimits.MaxLinkedIds, description = "The packages to update; empty for every package the repository publishes" }
                    },
                    required = new[] { "releaseId" }
                },
                args => RunAsync(access, async a =>
                {
                    PublishingToolArgs request = Read<PublishingToolArgs>(args);
                    return Answer(await a.OpenAsync(McpToolHelpers.ResolveCallerContext(), new PropagationOpenRequest { ReleaseId = request.ReleaseId, Packages = request.Packages ?? new List<string>() }, McpToolHelpers.CallToken).ConfigureAwait(false));
                }));

            register("settle_propagation",
                "Say that the repositories a propagation left for a person are taken care of, so their item leaves Needs You. Only a person does this; an agent's call is refused. Never returns a secret value.",
                new { type = "object", properties = new { propagationId = new { type = "string", description = "Propagation ID (pgn_ prefix)" } }, required = new[] { "propagationId" } },
                args => RunAsync(access, async a => Answer(await a.SettleAsync(McpToolHelpers.ResolveCallerContext(), Read<PublishingToolArgs>(args).PropagationId, McpToolHelpers.CallToken).ConfigureAwait(false))));

            register("start_release_workflow",
                "Publish a release through a workflow of its repository, where the vessel says a workflow publishes: starts the workflow, or pushes the tag that starts it, for exactly the version and commit a person approved. Needs Publish authority for the vessel. Armada follows the run; calling again for the same approval starts nothing twice and returns how it stands. Never returns a secret value.",
                new { type = "object", properties = new { releaseId = _ReleaseId, vesselId = new { type = "string", description = "Vessel ID (vsl_ prefix) of the release" } }, required = new[] { "releaseId", "vesselId" } },
                args => RunAsync(access, async a =>
                {
                    PublishingToolArgs request = Read<PublishingToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(request.VesselId)) return McpToolError.InvalidArgument("vesselId is required");
                    return Answer(await a.StartWorkflowAsync(McpToolHelpers.ResolveCallerContext(), request.VesselId, request.ReleaseId, McpToolHelpers.CallToken).ConfigureAwait(false));
                }));
        }

        #endregion

        #region Private-Methods

        private static async Task<object> RunAsync(PublishingAccess? access, Func<PublishingAccess, Task<object>> act)
        {
            return access == null ? McpToolError.Unavailable(_Unavailable) : await act(access).ConfigureAwait(false);
        }

        private static object Answer<T>(PublishingOutcome<T> outcome) where T : class
        {
            if (outcome.Value != null) return outcome.Value;
            string message = outcome.Message ?? "Not done";
            if (outcome.Status == 404) return McpToolError.NotFound(message);
            return outcome.Status == 400 ? McpToolError.InvalidArgument(message) : McpToolError.Conflict(message);
        }

        private static T Read<T>(JsonElement? args) where T : class, new()
        {
            return args.HasValue ? JsonSerializer.Deserialize<T>(args.Value, _JsonOptions) ?? new T() : new T();
        }

        #endregion
    }
}

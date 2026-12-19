namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Scaffolding;

    /// <summary>
    /// The tools of new repositories (AG-6.16): scaffold_vessel and preview_vessel_scaffold.
    /// </summary>
    public static class McpVesselScaffoldTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="scaffolds">Scaffold service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, VesselScaffoldService scaffolds)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(scaffolds);

            register(VesselScaffoldService.Tool,
                "Start a new project: create a repository and register it as a vessel. The repository starts from a template (a directory the Admiral offers) or from nothing; "
                + "with instructions a mission writes it first. The Admiral creates it under account with visibility using its own credential, pushes the first commit and registers the "
                + "vessel in fleetId. An employee needs CreateVessel for the account (a public repository needs an item that names its visibility) and Dispatch to the fleet; without "
                + "them a person decides. Outcomes: Registered, Scaffolding (a mission writes it first), Proposed (proposalId), or a refusal that lists the problems. "
                + "preview_vessel_scaffold answers what would happen and creates nothing.",
                Schema(),
                async args =>
                {
                    VesselScaffoldResult result = await scaffolds.ScaffoldAsync(McpToolHelpers.ResolveCallerContext(), Read(args), McpToolHelpers.CallToken).ConfigureAwait(false);
                    if (result.Outcome != VesselScaffoldOutcomeEnum.Refused) return result;
                    McpToolError error = McpToolError.InvalidArgument(result.Message);
                    if (result.Decision != null && !result.Decision.IsAllowed) error.Authority = AuthorityErrorDetail.From(result.Decision);
                    return error;
                });

            register("preview_vessel_scaffold",
                "What scaffold_vessel would do with the same arguments, without doing it: the host and the remote the repository would have, and the outcome (Registered, Scaffolding, "
                + "Proposed or Refused) with the problems.",
                Schema(),
                async args => await scaffolds.PreviewAsync(McpToolHelpers.ResolveCallerContext(), Read(args), McpToolHelpers.CallToken).ConfigureAwait(false));
        }

        private static VesselScaffoldRequest Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<VesselScaffoldRequest>(args.Value, _JsonOptions) ?? new VesselScaffoldRequest() : new VesselScaffoldRequest();
        }

        private static object Schema()
        {
            return new
            {
                type = "object",
                properties = new
                {
                    name = new { type = "string", description = "Repository name: letters, digits, dots, dashes, underscores" },
                    account = new { type = "string", description = "The user or organization that owns the repository" },
                    visibility = new { type = "string", @enum = Enum.GetNames<RepositoryVisibilityEnum>(), description = "Who can see it; default Private" },
                    fleetId = new { type = "string", description = "Fleet (flt_ prefix) the vessel joins" },
                    template = new { type = "string", description = "Template name; omit to start from nothing" },
                    description = new { type = "string", description = "One line about the repository" },
                    instructions = new { type = "string", description = "What a mission writes before the first commit; omit to commit the template as it is" },
                    defaultBranch = new { type = "string", description = "Default branch; default main" }
                },
                required = new[] { "name", "account", "fleetId" }
            };
        }
    }
}

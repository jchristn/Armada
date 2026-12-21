namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using Armada.Core.Models;
    using Armada.Core.Services.Organization;

    /// <summary>
    /// MCP tools for the company structure: preview and apply the reorganization of the built-in employees (docs/ORGANIZATIONS.md).
    /// </summary>
    public static class McpCompanyStructureTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="company">Company reorganization service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, CompanyReorganizationService company)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(company);

            register("preview_company_structure",
                "Say what reorganizing the built-in employees into the company structure (a CEO, VP Engineering with an Engineering Manager, VP Product) would change: each rename, new manager or employee, and move, and whether Needs You asked about it and how it was answered. No steps means the tenant has it already. Changes nothing.",
                new { type = "object", properties = new { } },
                async args => await company.PreviewAsync(McpToolHelpers.ResolveCallerContext(), McpToolHelpers.CallToken).ConfigureAwait(false));

            register(CompanyReorganizationService.AdoptTool,
                "Reorganize the built-in employees into the company structure, in place: they keep their ids, prompts, captain priorities, ladders, limits and history and take their new names (an employee a person renamed keeps its name), the managers are added, and everyone moves under its manager. Old names keep finding the employees. A signed-in person only; a freeze on the tenant refuses it. dryRun says what would change.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        dryRun = new { type = "boolean", description = "Say what would change and change nothing" },
                        reason = new { type = "string", description = "Why; recorded on the revisions it writes" }
                    }
                },
                async args =>
                {
                    CompanyReorganizationRequest request = args.HasValue ? JsonSerializer.Deserialize<CompanyReorganizationRequest>(args.Value, _JsonOptions) ?? new CompanyReorganizationRequest() : new CompanyReorganizationRequest();
                    return await company.AdoptAsync(McpToolHelpers.ResolveCallerContext(), request, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }
    }
}

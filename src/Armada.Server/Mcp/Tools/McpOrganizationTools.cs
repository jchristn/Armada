namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Organization;

    /// <summary>
    /// MCP tools for organization manifests (export, preview, apply, revert), organization advice and the preview of who
    /// does each stage of a pipeline.
    /// </summary>
    public static class McpOrganizationTools
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="manifests">Organization manifest service.</param>
        /// <param name="advice">Organization advice service.</param>
        /// <param name="stages">Stage resolution preview service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, OrganizationManifestService manifests, OrganizationAdviceService advice, StageResolutionPreviewService stages)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(manifests);
            ArgumentNullException.ThrowIfNull(advice);
            ArgumentNullException.ThrowIfNull(stages);

            object manifest = new { type = "string", description = "The manifest, YAML starting with apiVersion: " + OrganizationManifest.CurrentApiVersion + " (docs/ORG_MANIFESTS.md)" };
            object reason = new { type = "string", description = "Why; recorded on the apply and on every revision it writes" };
            object grantAuthority = new { type = "boolean", description = "Grant the authority the manifest asks for. A signed-in person with an elevation only; without it the asks go on the checklist" };
            object only = new { type = "array", items = new { type = "string" }, description = "Apply only these employees of the manifest, by name" };

            register("export_manifest",
                "Write the employees you may see, or the subtree below one, as an organization manifest (YAML): executives, employees, managers, duties, instructions, routing by captain and login name, and authority as requests. Never writes secrets, secret grants, people or ids.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employeeId = new { type = "string", description = "Employee id or name at the top; omit for everyone" },
                        name = new { type = "string", description = "Name written in the manifest" }
                    }
                },
                async args =>
                {
                    OrganizationManifestArgs request = Read(args);
                    return await manifests.ExportAsync(McpToolHelpers.ResolveCallerContext(), new ManifestExportRequest { RootEmployeeId = request.EmployeeId, Name = request.Name }, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("preview_manifest",
                "Say what applying an organization manifest would do: each create, change, move, retire, template and grant with its line, and the setup checklist. A manifest that does not validate comes back with Valid false and each error with its line. Changes nothing.",
                new { type = "object", properties = new { manifest, grantAuthority, only }, required = new[] { "manifest" } },
                async args => await manifests.PreviewAsync(McpToolHelpers.ResolveCallerContext(), Request(Read(args)), McpToolHelpers.CallToken).ConfigureAwait(false));

            register("apply_manifest",
                "Apply an organization manifest: hire, change, move and retire employees as it says, with revisions of origin Manifest, and record the apply so that revert_manifest undoes it. Ends with a setup checklist in the order to do it. Employees left out of the file are untouched. A run of an employee applies what its own authority covers and files the rest as one request in Needs You. A manifest that does not validate is refused with ManifestInvalid, naming the line of each error.",
                new { type = "object", properties = new { manifest, reason, grantAuthority, only }, required = new[] { "manifest" } },
                async args =>
                {
                    OrganizationManifestArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.Manifest)) return McpToolError.InvalidArgument("manifest is required");
                    return await manifests.ApplyAsync(McpToolHelpers.ResolveCallerContext(), Request(request), McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("revert_manifest",
                "Undo a manifest apply, last step first: retire the employees it hired, roll back the definitions it changed, move employees back and revoke what it granted. A step whose employee changed again since is left, with the reason. A signed-in person only.",
                new
                {
                    type = "object",
                    properties = new { applyId = new { type = "string", description = "Manifest apply id (mfa_ prefix)" }, reason = new { type = "string" } },
                    required = new[] { "applyId" }
                },
                async args =>
                {
                    OrganizationManifestArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.ApplyId)) return McpToolError.InvalidArgument("applyId is required");
                    return await manifests.RevertAsync(McpToolHelpers.ResolveCallerContext(), request.ApplyId.Trim(), new ManifestRevertRequest { Reason = request.Reason }, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("get_organization_advice",
                "Read advice about the organization: employees with no work in 30 days, managers at their span limit, two employees with the same definition, employees no captain may serve, and Agent Cards that fail the lint. Each comes with a suggestion. Changes nothing. A run of an employee sees its own subtree.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        kind = new { type = "string", @enum = Enum.GetNames<OrganizationAdviceKindEnum>() },
                        employeeId = new { type = "string", description = "Only the subtree below this employee" },
                        maxResults = McpPagingSchema.MaxResults(100),
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken
                    }
                },
                async args =>
                {
                    OrganizationManifestArgs request = Read(args);
                    OrganizationAdviceQuery query = request.ApplyTo(new OrganizationAdviceQuery());
                    query.Kind = request.Kind;
                    query.EmployeeId = request.EmployeeId;
                    return await advice.ReadAsync(McpToolHelpers.ResolveCallerContext(), query, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("preview_stage_resolution",
                "Say who would do each stage of a pipeline if it were dispatched now, and why: the employee assigned, the one the stage names, the nearest employee with the duty below the employee that dispatches, a shared employee with the duty, or the built-in one. Given a title or description it also says whether the dispatch would reroute the work. Changes nothing.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        pipeline = new { type = "string", description = "Pipeline name or id" },
                        dispatchingEmployee = new { type = "string", description = "Employee id or name whose dispatch to preview; a run defaults to itself" },
                        employeeId = new { type = "string", description = "Employee assigned to the work, as on a dispatch" },
                        duty = new { type = "string", @enum = Enum.GetNames<DutyEnum>(), description = "Duty assigned to the work" },
                        title = new { type = "string", description = "Title of the mission; with it or description the answer has routingAdvice, as a dispatch does" },
                        description = new { type = "string", description = "Brief of the mission" },
                        mode = new { type = "string", @enum = Enum.GetNames<MissionModeEnum>() },
                        ownedPaths = new { type = "array", items = new { type = "string" } },
                        workspaceKind = McpWorkspaceSchema.Kind(),
                        pipelineIsDefault = new { type = "boolean", description = "True when the dispatch would not name this pipeline, the vessel's or fleet's default" }
                    },
                    required = new[] { "pipeline" }
                },
                async args =>
                {
                    OrganizationManifestArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.Pipeline)) return McpToolError.InvalidArgument("pipeline is required");
                    StageResolutionPreviewRequest preview = new StageResolutionPreviewRequest { DispatchingEmployee = request.DispatchingEmployee, Employee = request.EmployeeId, Duty = request.Duty,
                        Title = request.Title, Description = request.Description, Mode = request.Mode ?? MissionModeEnum.Implementation, OwnedPaths = request.OwnedPaths, WorkspaceKind = request.WorkspaceKind ?? WorkspaceKindEnum.Dock, PipelineIsDefault = request.PipelineIsDefault };
                    return await stages.PreviewAsync(McpToolHelpers.ResolveCallerContext(), request.Pipeline, preview, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }

        #endregion

        #region Private-Methods

        private static OrganizationManifestArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<OrganizationManifestArgs>(args.Value, _JsonOptions) ?? new OrganizationManifestArgs() : new OrganizationManifestArgs();
        }

        private static ManifestApplyRequest Request(OrganizationManifestArgs args)
        {
            return new ManifestApplyRequest { Manifest = args.Manifest, Reason = args.Reason, GrantAuthority = args.GrantAuthority, Only = args.Only ?? new List<string>() };
        }

        #endregion
    }
}

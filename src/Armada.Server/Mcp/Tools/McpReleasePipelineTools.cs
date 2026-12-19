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
    using Armada.Core.Services.Releases;

    /// <summary>
    /// Registers the MCP tools of registries and releases (AG-8.9 to AG-8.15). None returns a secret value. Storing a key,
    /// granting it, starting a release, and approving a version or a withdrawal are a person's acts and have no tool.
    /// </summary>
    public static class McpReleasePipelineTools
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } };
        private static readonly object _ReleaseId = new { type = "string", description = "Release ID (" + Constants.ReleaseIdPrefix + " prefix)" };
        private static readonly object _RegistryId = new { type = "string", description = "Registry ID (" + Constants.RegistryIdPrefix + " prefix)" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Registers one tool.</param>
        /// <param name="releases">The release pipeline, or null: the tools then answer unavailable.</param>
        /// <exception cref="ArgumentNullException">The registration delegate is null.</exception>
        public static void Register(RegisterToolDelegate register, ReleasePipelineService? releases)
        {
            ArgumentNullException.ThrowIfNull(register);
            RegisterRegistries(register, releases);
            RegisterReleases(register, releases);
        }

        #endregion

        #region Private-Methods

        private static void RegisterRegistries(RegisterToolDelegate register, ReleasePipelineService? releases)
        {
            object packages = new
            {
                type = "array", maxItems = CollectionLimits.MaxLinkedIds, description = "The packages vessels publish there",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        vesselId = new { type = "string", description = "Vessel ID (vsl_ prefix)" }, package = new { type = "string", description = "Package name at the registry" },
                        artifactPattern = new { type = "string", description = "Which built file it is, such as *.nupkg" }, platforms = new { type = "string", description = "Image platforms, comma-separated" },
                        publishCommand = new { type = "string", description = "Command that pushes, when the default does not fit. {artifact}, {package}, {version}, {url} and {tag} are filled in" },
                        installCommand = new { type = "string", description = "Command that installs it for the check" }, withdrawCommand = new { type = "string", description = "Command that withdraws it" }
                    },
                    required = new[] { "vesselId", "package" }
                }
            };
            object fields = new
            {
                registryId = _RegistryId, name = new { type = "string", description = "Name" }, kind = new { type = "string", @enum = Enum.GetNames<RegistryKindEnum>(), description = "Kind. It never changes" },
                url = new { type = "string", description = "Address, without a user name or password" }, publishUrl = new { type = "string", description = "Address that takes pushes, when it is another one" },
                keyPageUrl = new { type = "string", description = "Page where the registry issues keys" }, secretId = new { type = "string", description = "Vault secret ID (sec_ prefix) that holds the key. Never the key" },
                keyReach = new { type = "string", description = "What the key can do at the registry, such as one package or every package of an account" },
                keyIssuedUtc = new { type = "string", description = "ISO 8601 time the key was issued" }, keyExpiresUtc = new { type = "string", description = "ISO 8601 time the key ends" },
                brokered = new { type = "boolean", description = "Armada pushes itself and no captain gets the key" }, enabled = new { type = "boolean", description = "Whether releases use it" }, packages
            };

            register("add_registry",
                "Add a package registry that vessels publish to: its address, the secret that holds its key, and the packages. A person stores the key in the vault and grants it to the employee that publishes. Publishes nothing. Never returns a secret value.",
                new { type = "object", properties = fields, required = new[] { "name", "kind", "url" } },
                args => RunAsync(releases, async r => await r.Parts.Registries.CreateAsync(McpToolHelpers.ResolveCallerContext(), Read<RegistryToolArgs>(args).ApplyTo(new PackageRegistry()), McpToolHelpers.CallToken).ConfigureAwait(false)));

            register("update_registry",
                "Change a package registry. What is left out stays as it is; packages replaces the whole list. The address does not change while a release publishes there. Never returns a secret value.",
                new { type = "object", properties = fields, required = new[] { "registryId" } },
                args => RunAsync(releases, async r =>
                {
                    RegistryToolArgs request = Read<RegistryToolArgs>(args);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    PackageRegistry stored = await r.Parts.Registries.ReadAsync(caller, request.RegistryId, McpToolHelpers.CallToken).ConfigureAwait(false) ?? throw new KeyNotFoundException("Registry not found");
                    return await r.Parts.Registries.UpdateAsync(caller, stored.Id, request.ApplyTo(stored), McpToolHelpers.CallToken).ConfigureAwait(false);
                }));

            register("remove_registry",
                "Remove a package registry from Armada. What was published stays at the registry. Refused while a release publishes there. Never returns a secret value.",
                new { type = "object", properties = new { registryId = _RegistryId }, required = new[] { "registryId" } },
                args => RunAsync(releases, async r =>
                {
                    string id = Read<RegistryToolArgs>(args).RegistryId;
                    if (!await r.Parts.Registries.DeleteAsync(McpToolHelpers.ResolveCallerContext(), id, McpToolHelpers.CallToken).ConfigureAwait(false)) throw new KeyNotFoundException("Registry not found");
                    return new { Status = "deleted", RegistryId = id };
                }));

            register("probe_registry",
                "Ask whether a package registry answers and takes its key. Changes nothing at the registry. Never returns a secret value.",
                new { type = "object", properties = new { registryId = _RegistryId }, required = new[] { "registryId" } },
                args => RunAsync(releases, async r => await r.Parts.Registries.ProbeAsync(McpToolHelpers.ResolveCallerContext(), Read<RegistryToolArgs>(args).RegistryId, "", "", McpToolHelpers.CallToken).ConfigureAwait(false)));

            register("check_published",
                "Ask a registry whether it holds a version of a package and with which digest. Unreachable and NeedsCredential mean that the registry gave no answer, never that the version is absent. RemovedForever means that the version can never be published again. Never returns a secret value.",
                new { type = "object", properties = new { registryId = _RegistryId, package = new { type = "string", description = "Package" }, version = new { type = "string", description = "Version" } }, required = new[] { "registryId", "package", "version" } },
                args => RunAsync(releases, async r =>
                {
                    RegistryToolArgs request = Read<RegistryToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(request.Package) || String.IsNullOrWhiteSpace(request.Version)) throw new ArgumentException("package and version are required");
                    return await r.Parts.Registries.ProbeAsync(McpToolHelpers.ResolveCallerContext(), request.RegistryId, request.Package, request.Version, McpToolHelpers.CallToken).ConfigureAwait(false);
                }));
        }

        private static void RegisterReleases(RegisterToolDelegate register, ReleasePipelineService? releases)
        {
            register("preview_release",
                "Say what a release of a vessel would do, and start nothing: the proposed version and why, the changes, the files, packages, registries and commands, the secrets by name, and every condition that does not hold yet. A person starts the release. Never returns a secret value.",
                new { type = "object", properties = new { vesselId = new { type = "string", description = "Vessel ID (vsl_ prefix)" }, employeeId = new { type = "string", description = "Employee ID (emp_ prefix) that would publish, when several could" } }, required = new[] { "vesselId" } },
                args => RunAsync(releases, async r =>
                {
                    ReleaseToolArgs request = Read<ReleaseToolArgs>(args);
                    return await r.PreviewAsync(McpToolHelpers.ResolveCallerContext(), new ReleaseStartRequest { VesselId = request.VesselId, EmployeeId = request.EmployeeId }, McpToolHelpers.CallToken).ConfigureAwait(false);
                }));

            register("propose_version",
                "Propose the version of a release with a reason a person can judge by, while the version is open. It approves nothing: a person does. Never returns a secret value.",
                new { type = "object", properties = new { releaseId = _ReleaseId, version = new { type = "string", description = "The version, such as 1.4.0" }, reason = new { type = "string", description = "Why this number fits the changes" } }, required = new[] { "releaseId", "version", "reason" } },
                args => RunAsync(releases, async r =>
                {
                    ReleaseToolArgs request = Read<ReleaseToolArgs>(args);
                    return await r.ProposeVersionAsync(McpToolHelpers.ResolveCallerContext(), new ReleaseVersionProposalRequest { ReleaseId = request.ReleaseId, Version = request.Version, Reason = request.Reason }, McpToolHelpers.CallToken).ConfigureAwait(false);
                }));

            register("propose_withdrawal",
                "Ask a person to withdraw a published release, with the reason. Nothing is withdrawn until they approve it, and the number is never used again. Publish authority does not cover it. Never returns a secret value.",
                new { type = "object", properties = new { releaseId = _ReleaseId, reason = new { type = "string", description = "What is wrong with it, for whoever decides" } }, required = new[] { "releaseId", "reason" } },
                args => RunAsync(releases, async r =>
                {
                    ReleaseToolArgs request = Read<ReleaseToolArgs>(args);
                    return await r.ProposeWithdrawalAsync(McpToolHelpers.ResolveCallerContext(), request.ReleaseId, new ReleaseWithdrawRequest { Reason = request.Reason }, McpToolHelpers.CallToken).ConfigureAwait(false);
                }));

            register("claim_publish_intent",
                "For the Publish stage of a release: the publish intents it holds at its registry, with the state of each. A version belongs to one release, and Armada claimed it before this stage began. Never returns a secret value.",
                new { type = "object", properties = new { releaseId = _ReleaseId }, required = new[] { "releaseId" } },
                args => RunAsync(releases, async r => new EnumerationResult<PublishIntent> { Objects = await r.ClaimAsync(McpToolHelpers.ResolveCallerContext(), Read<ReleaseToolArgs>(args).ReleaseId, McpToolHelpers.CallToken).ConfigureAwait(false) }));

            register("publish_package",
                "For the Publish stage of a release at a brokered registry: Armada pushes the verified files of one publish intent itself, with a key you never see. Every release condition is checked first. Call it once for each intent; when it fails, report what it said and do not call it again. Never returns a secret value.",
                new { type = "object", properties = new { intentId = new { type = "string", description = "Publish intent ID (" + Constants.PublishIntentIdPrefix + " prefix)" } }, required = new[] { "intentId" } },
                args => RunAsync(releases, async r => new { Message = await r.PublishPackageAsync(McpToolHelpers.ResolveCallerContext(), Read<ReleaseToolArgs>(args).IntentId, McpToolHelpers.CallToken).ConfigureAwait(false) }));
        }

        private static async Task<object> RunAsync<T>(ReleasePipelineService? releases, Func<ReleasePipelineService, Task<T>> act) where T : class
        {
            if (releases == null) return McpToolError.Unavailable("Releases are not available on this Admiral.");
            try
            {
                return await act(releases).ConfigureAwait(false);
            }
            catch (OrganizationRefusedException ex)
            {
                AgentActScope.Refused(ex.Code);
                McpToolError error = ex.Code == "Forbidden" || ex.Code == "PersonOnly" ? McpToolError.Forbidden(ex.Message, ex.Code) : McpToolError.Conflict(ex.Message, ex.Code);
                error.Condition = (ex as ReleaseBlockedException)?.Condition;
                return error;
            }
            catch (KeyNotFoundException ex)
            {
                return McpToolError.NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return McpToolError.InvalidArgument(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return McpToolError.Conflict(ex.Message);
            }
        }

        private static T Read<T>(JsonElement? args) where T : class, new()
        {
            return args.HasValue ? JsonSerializer.Deserialize<T>(args.Value, _JsonOptions) ?? new T() : new T();
        }

        #endregion
    }
}

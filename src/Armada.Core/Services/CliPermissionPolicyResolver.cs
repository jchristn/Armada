namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Resolves the CLI tool permission policy of a captain launch. The first source that has one decides.
    /// <para>Turns of a conversation (and milestone narrations):</para>
    /// <list type="number">
    /// <item>the conversation's CliPermissionPolicy;</item>
    /// <item>the employee's CliPermissionPolicy;</item>
    /// <item>the captain's CliPermissionPolicy, except that a captain-level Bypass counts only when
    /// Permissions.TurnDefaultPolicy is Bypass too (any user of the tenant can start a turn);</item>
    /// <item>Permissions.TurnDefaultPolicy (default ApproveInArmada).</item>
    /// </list>
    /// <para>Missions:</para>
    /// <list type="number">
    /// <item>the run's Approve all choice, which is Bypass;</item>
    /// <item>the employee's CliPermissionPolicy;</item>
    /// <item>the captain's CliPermissionPolicy;</item>
    /// <item>Permissions.MissionDefaultPolicy (default Bypass).</item>
    /// </list>
    /// A Deny rule for every tool that applies to a mission turns Bypass into Refuse, unless the run was approved as a
    /// whole: with the bypass flag the CLI never asks, so the rule would not be seen. Finally, ApproveInArmada falls back to
    /// Refuse when the runtime has no prompt hook (see <see cref="SupportsPromptHook"/>), a Claude Code, Mux or Pi launch has
    /// no scoped MCP token, or the launch runs on a Harbor that cannot send the runtime's prompts to Armada (it advertises
    /// <see cref="Armada.Core.Harbor.HarborProtocol.CliPermissionPromptCapability"/> when it can).
    /// </summary>
    public static class CliPermissionPolicyResolver
    {
        #region Public-Members

        /// <summary>
        /// Name of the Armada MCP tool CLI captains call for permission prompts.
        /// </summary>
        public const string PromptToolName = "cli_permission_prompt";

        /// <summary>
        /// The name Claude Code uses for <see cref="PromptToolName"/> on the scoped "armada" MCP server (the value of
        /// --permission-prompt-tool).
        /// </summary>
        public const string ClaudePromptToolName = "mcp__armada__" + PromptToolName;

        /// <summary>
        /// Start of every policy note (<see cref="CliPermissionResolution.Note"/>).
        /// </summary>
        public const string NotePrefix = "CLI tool permissions: ";

        /// <summary>
        /// Label the Admiral writes before a note in a mission log (the line reads "[time] Armada: CLI tool permissions:
        /// ..."). <see cref="FindMissionLogNote"/> reads it back.
        /// </summary>
        public const string MissionLogNoteLabel = "Armada: ";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a runtime has a permission prompt hook Armada drives (ApproveInArmada is honored): Claude Code and Mux
        /// (1.5.0 or later, see <see cref="MuxCapabilities"/>) through --permission-prompt-tool, pi through Armada's
        /// permission gate extension (<c>--extension armada-permission-gate.ts</c>, whose tool_call hook calls the prompt
        /// tool), and API-endpoint captains, whose built-in shell tool runs in-process behind Armada's own gate.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <returns>True for Claude Code, Pi, ApiEndpoint, and a Mux CLI that supports --permission-prompt-tool.</returns>
        public static bool SupportsPromptHook(AgentRuntimeEnum runtime)
        {
            if (runtime == AgentRuntimeEnum.ClaudeCode || runtime == AgentRuntimeEnum.ApiEndpoint || runtime == AgentRuntimeEnum.Pi) return true;
            return runtime == AgentRuntimeEnum.Mux && MuxCapabilities.SupportsPermissionPromptTool();
        }

        /// <summary>
        /// Whether Armada can make a runtime ask about every tool call, whatever the CLI's own settings allow (AG-8.12). Mux
        /// cannot: its configuration may approve tools itself, and no flag is known to switch that off.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <returns>True when it can.</returns>
        public static bool CanAskEveryTool(AgentRuntimeEnum runtime)
        {
            return runtime == AgentRuntimeEnum.ClaudeCode || runtime == AgentRuntimeEnum.ApiEndpoint || runtime == AgentRuntimeEnum.Pi;
        }

        /// <summary>
        /// Whether a runtime reaches Armada's permission prompt tool over its scoped MCP connection, so ApproveInArmada
        /// needs a run token.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <returns>True for Claude Code, Mux and Pi.</returns>
        public static bool PromptsOverMcp(AgentRuntimeEnum runtime)
        {
            return runtime == AgentRuntimeEnum.ClaudeCode || runtime == AgentRuntimeEnum.Mux || runtime == AgentRuntimeEnum.Pi;
        }

        /// <summary>
        /// Resolve the policy of a conversation turn.
        /// </summary>
        /// <param name="settings">Admiral settings.</param>
        /// <param name="thread">Thread, or null.</param>
        /// <param name="captain">Captain.</param>
        /// <param name="hasSessionToken">Whether the turn's captain gets a run token.</param>
        /// <returns>The resolution; never null.</returns>
        public static CliPermissionResolution ResolveForAsk(ArmadaSettings settings, Conversation? thread, Captain captain, bool hasSessionToken)
        {
            return ResolveForAsk(settings, thread, captain, hasSessionToken, false, null);
        }

        /// <summary>
        /// Resolve the policy of a conversation turn whose employee is not known, where the turn may run on a Harbor.
        /// </summary>
        /// <param name="settings">Admiral settings.</param>
        /// <param name="thread">Thread, or null.</param>
        /// <param name="captain">Captain.</param>
        /// <param name="hasSessionToken">Whether the turn's captain gets a run token.</param>
        /// <param name="harborCanPrompt">Whether a connected Harbor can send the runtime's permission prompts to Armada.</param>
        /// <returns>The resolution; never null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> or <paramref name="captain"/> is null.</exception>
        public static CliPermissionResolution ResolveForAsk(ArmadaSettings settings, Conversation? thread, Captain captain, bool hasSessionToken, bool harborCanPrompt)
        {
            return ResolveForAsk(settings, thread, captain, hasSessionToken, harborCanPrompt, null);
        }

        /// <summary>
        /// Resolve the policy of a conversation turn, where the turn may run on a Harbor (chosen when it launches).
        /// </summary>
        /// <param name="settings">Admiral settings.</param>
        /// <param name="thread">Thread, or null.</param>
        /// <param name="captain">Captain.</param>
        /// <param name="hasSessionToken">Whether the turn's captain gets a run token.</param>
        /// <param name="harborCanPrompt">Whether a connected Harbor the turn may run on can send the runtime's permission
        /// prompts to Armada (see <see cref="Armada.Core.Harbor.HarborProtocol.CliPermissionPromptCapability"/>).</param>
        /// <param name="employee">The executive who answers, or null.</param>
        /// <returns>The resolution; never null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> or <paramref name="captain"/> is null.</exception>
        public static CliPermissionResolution ResolveForAsk(ArmadaSettings settings, Conversation? thread, Captain captain, bool hasSessionToken, bool harborCanPrompt, Employee? employee)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (captain == null) throw new ArgumentNullException(nameof(captain));

            CliPermissionResolution resolution = new CliPermissionResolution();
            if (thread != null && thread.CliPermissionPolicy.HasValue)
            {
                resolution.Requested = thread.CliPermissionPolicy.Value;
                resolution.Source = CliPermissionPolicySourceEnum.Conversation;
            }
            else if (employee?.CliPermissionPolicy != null)
            {
                resolution.Requested = employee.CliPermissionPolicy.Value;
                resolution.Source = CliPermissionPolicySourceEnum.Employee;
            }
            else if (captain.CliPermissionPolicy.HasValue && (captain.CliPermissionPolicy.Value != CliPermissionPolicyEnum.Bypass || settings.Permissions.TurnDefaultPolicy == CliPermissionPolicyEnum.Bypass))
            {
                resolution.Requested = captain.CliPermissionPolicy.Value;
                resolution.Source = CliPermissionPolicySourceEnum.Captain;
            }
            else
            {
                resolution.Requested = settings.Permissions.TurnDefaultPolicy;
                resolution.Source = CliPermissionPolicySourceEnum.ServerDefault;
            }

            ApplyFallback(resolution, captain.Runtime, hasSessionToken, false, harborCanPrompt);
            resolution.Note = BuildNote(resolution, captain.Runtime, true);
            return resolution;
        }

        /// <summary>
        /// Resolve the policy of a mission launch.
        /// </summary>
        /// <param name="settings">Admiral settings.</param>
        /// <param name="captain">Captain.</param>
        /// <param name="employee">Employee the mission is for, or null.</param>
        /// <param name="hasSessionToken">Whether the launch carries a run token.</param>
        /// <param name="remoteHarbor">Whether the launch runs on a Harbor.</param>
        /// <param name="harborCanPrompt">With <paramref name="remoteHarbor"/>, whether that Harbor can send the runtime's
        /// permission prompts to Armada.</param>
        /// <param name="approvalOptions">Approval choices of the run, or null.</param>
        /// <param name="deniesEveryTool">Whether a Deny rule for every tool applies (see <see cref="DeniesEveryTool"/>).</param>
        /// <returns>The resolution; never null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> or <paramref name="captain"/> is null.</exception>
        public static CliPermissionResolution ResolveForMission(ArmadaSettings settings, Captain captain, Employee? employee, bool hasSessionToken, bool remoteHarbor, bool harborCanPrompt = false, RunApprovalOptions? approvalOptions = null, bool deniesEveryTool = false)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (captain == null) throw new ArgumentNullException(nameof(captain));

            CliPermissionResolution resolution = new CliPermissionResolution();
            if (approvalOptions?.ApproveAll == true)
            {
                resolution.Requested = CliPermissionPolicyEnum.Bypass;
                resolution.Source = CliPermissionPolicySourceEnum.RunApproval;
            }
            else if (employee?.CliPermissionPolicy != null)
            {
                resolution.Requested = employee.CliPermissionPolicy.Value;
                resolution.Source = CliPermissionPolicySourceEnum.Employee;
            }
            else if (captain.CliPermissionPolicy.HasValue)
            {
                resolution.Requested = captain.CliPermissionPolicy.Value;
                resolution.Source = CliPermissionPolicySourceEnum.Captain;
            }
            else
            {
                resolution.Requested = settings.Permissions.MissionDefaultPolicy;
                resolution.Source = CliPermissionPolicySourceEnum.ServerDefault;
            }

            if (deniesEveryTool && resolution.Requested == CliPermissionPolicyEnum.Bypass && resolution.Source != CliPermissionPolicySourceEnum.RunApproval)
            {
                resolution.Requested = CliPermissionPolicyEnum.Refuse;
                resolution.Source = CliPermissionPolicySourceEnum.DenyRule;
            }

            ApplyFallback(resolution, captain.Runtime, hasSessionToken, remoteHarbor, harborCanPrompt);
            resolution.Note = BuildNote(resolution, captain.Runtime, false);
            return resolution;
        }

        /// <summary>
        /// Whether one of the rules denies every tool.
        /// </summary>
        /// <param name="rules">Rules that apply to the run.</param>
        /// <returns>True when a Deny rule has the pattern <c>*</c>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="rules"/> is null.</exception>
        public static bool DeniesEveryTool(IEnumerable<CliPermissionRule> rules)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            return rules.Any(r => r.Action == CliPermissionRuleActionEnum.Deny && r.Pattern == CliPermissionRulePattern.EveryTool);
        }

        /// <summary>
        /// The policy note the Admiral wrote into a mission log when it launched the captain (the line
        /// <see cref="MissionLogNoteLabel"/> + <see cref="NotePrefix"/>...), the last one when the text holds several
        /// launches.
        /// </summary>
        /// <param name="log">Mission log text (or its first lines), or null.</param>
        /// <returns>The note, starting with <see cref="NotePrefix"/>, or null when the text has none.</returns>
        public static string? FindMissionLogNote(string? log)
        {
            if (String.IsNullOrEmpty(log)) return null;
            string marker = MissionLogNoteLabel + NotePrefix;
            string? found = null;
            foreach (string raw in log!.Replace("\r\n", "\n").Split('\n'))
            {
                int at = raw.IndexOf(marker, StringComparison.Ordinal);
                if (at < 0) continue;
                string note = raw.Substring(at + MissionLogNoteLabel.Length).Trim();
                if (note.Length > NotePrefix.Length) found = note;
            }

            return found;
        }

        #endregion

        #region Private-Methods

        private static void ApplyFallback(CliPermissionResolution resolution, AgentRuntimeEnum runtime, bool hasSessionToken, bool remoteHarbor, bool harborCanPrompt)
        {
            resolution.Effective = resolution.Requested;
            resolution.FallbackReason = null;
            if (resolution.Requested != CliPermissionPolicyEnum.ApproveInArmada) return;

            // A Harbor prompts only over the scoped MCP connection (Claude Code, Mux, Pi); an API-endpoint captain's in-process
            // gate exists only on the Admiral.
            bool harborPrompts = harborCanPrompt && PromptsOverMcp(runtime);
            if (remoteHarbor && !harborPrompts) resolution.FallbackReason = CliPermissionFallbackReasonEnum.RemoteHarbor;
            else if (!remoteHarbor && !harborPrompts && !SupportsPromptHook(runtime)) resolution.FallbackReason = CliPermissionFallbackReasonEnum.RuntimeUnsupported;
            else if (PromptsOverMcp(runtime) && !hasSessionToken) resolution.FallbackReason = CliPermissionFallbackReasonEnum.NoSessionToken;

            if (resolution.FallbackReason.HasValue) resolution.Effective = CliPermissionPolicyEnum.Refuse;
        }

        private static string BuildNote(CliPermissionResolution resolution, AgentRuntimeEnum runtime, bool ask)
        {
            string from;
            switch (resolution.Source)
            {
                case CliPermissionPolicySourceEnum.RunApproval: from = "this run's Approve all override"; break;
                case CliPermissionPolicySourceEnum.Conversation: from = "this conversation's CLI tools setting"; break;
                case CliPermissionPolicySourceEnum.Employee: from = "the employee's CLI tool permission policy"; break;
                case CliPermissionPolicySourceEnum.DenyRule: from = "a Deny rule for every tool"; break;
                case CliPermissionPolicySourceEnum.Captain: from = "the captain's CLI tool permission policy"; break;
                default: from = ask ? "the server default (Permissions.TurnDefaultPolicy)" : "the server default (Permissions.MissionDefaultPolicy)"; break;
            }

            string where = ask
                ? "Change it in the conversation header (CLI tools), on the employee or the captain, or in Settings > Server > CLI Tool Permissions."
                : "Change it on the employee or the captain, or in Settings > Server > CLI Tool Permissions.";
            if (resolution.Source == CliPermissionPolicySourceEnum.DenyRule) where = "Delete the rule in Settings > Security > CLI Tool Permissions.";

            string text = NotePrefix + resolution.Effective + " (from " + from + ").";
            if (resolution.FallbackReason.HasValue)
            {
                string why;
                switch (resolution.FallbackReason.Value)
                {
                    case CliPermissionFallbackReasonEnum.RuntimeUnsupported:
                        why = runtime == AgentRuntimeEnum.Mux
                            ? "neither the Admiral host nor a connected Harbor has Mux " + MuxCapabilities.PermissionPromptToolVersion.ToString(3) + " or later, which added --permission-prompt-tool"
                            : "this captain's runtime has no permission prompt hook Armada can answer";
                        break;
                    case CliPermissionFallbackReasonEnum.NoSessionToken: why = "the launch has no run token (nobody owns the mission)"; break;
                    default:
                        why = runtime == AgentRuntimeEnum.Mux
                            ? "the captain runs on a Harbor that cannot send Mux permission prompts to Armada (update the Harbor, and install Mux " + MuxCapabilities.PermissionPromptToolVersion.ToString(3) + " or later there)"
                            : "the captain runs on a Harbor that cannot send its permission prompts to Armada (update the Harbor)";
                        break;
                }

                text = NotePrefix + "ApproveInArmada requested (from " + from + "), running as Refuse because " + why + ".";
            }

            if (resolution.Effective == CliPermissionPolicyEnum.Refuse)
                text += " Tools that need approval (such as shell commands) are refused. " + where;
            else if (resolution.Effective == CliPermissionPolicyEnum.ApproveInArmada)
                text += " Tools that need approval wait for an approver in Armada (Needs You). " + where;
            else
                text += " The CLI runs with its permission-bypass flag. " + where;
            return text;
        }

        #endregion
    }
}

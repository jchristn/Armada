namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// What a call made with a run token may do and see.
    /// <para>
    /// The authority gate decides what a run may do. A mission's employee is also refused every read that is not listed here. It may submit its result, read the work around
    /// it, and keep memories. It starts no work, whatever the person it works for may start. It sees its own mission and
    /// voyage, the missions of itself and of the employees below it, its vessel, captain and dock, and what is shared; and
    /// never anything the person it works for could not see.
    /// </para>
    /// <para>
    /// A conversation turn keeps the person's reach, because every change it asks for becomes a proposal in its thread.
    /// </para>
    /// </summary>
    public static class McpRunScope
    {
        #region Public-Members

        /// <summary>
        /// Tools a mission's employee may call to finish its work. They stay open during a freeze.
        /// </summary>
        public static readonly IReadOnlyList<string> FinishTools = new List<string>
        {
            "armada_submit_plan",
            "armada_submit_verdict",
            "armada_submit_result",
            "armada_submit_report",
            "armada_submit_triage",
            "armada_submit_release",
            "armada_submit_wake_outcome",
            "armada_amend_plan",
            "dispose_finding",
            "verify_finding",
            "cli_permission_prompt"
        }.AsReadOnly();

        /// <summary>
        /// The tool that saves a file of the work in hand. It stays open during a freeze, and is refused to a run that writes nothing.
        /// </summary>
        public const string SaveTool = "put_artifact";

        /// <summary>
        /// The one tool that is not a read which a turn that answers a consult may call.
        /// </summary>
        public const string ConsultTool = "consult_employee";

        /// <summary>
        /// Tools every mission's employee may call to read. The duty of its stage may add more (<see cref="DutyToolsAsync"/>).
        /// </summary>
        public static readonly IReadOnlyList<string> ReadTools = new List<string>
        {
            "compare_revisions",
            "enumerate",
            "find_employees",
            "get_agent_card",
            "get_artifact",
            "get_attention_summary",
            "get_captain",
            "get_consult",
            "get_dock",
            "get_employee",
            "get_fleet",
            "get_handoff_artifact",
            "get_insights",
            "get_lineage_summary",
            "get_memory",
            "get_mission_attempts",
            "get_mission_diff",
            "get_mission_log",
            "get_mission_submissions",
            "get_organization_advice",
            "get_organization_tree",
            "get_pipeline",
            "get_playbook",
            "get_prompt_template",
            "get_secret",
            "get_team_performance",
            "get_vessel",
            "list_handoff_artifacts",
            "mission_status",
            "preview_stage_resolution",
            "search_memory",
            "voyage_status"
        }.AsReadOnly();

        /// <summary>
        /// Tools a mission's employee may call to record what it learned.
        /// </summary>
        public static readonly IReadOnlyList<string> RecordTools = new List<string>
        {
            "create_memory",
            "file_finding",
            "delete_memory",
            "update_memory",
            UpdateVesselContextTool
        }.AsReadOnly();

        #endregion

        #region Private-Members

        private const string UpdateVesselContextTool = "update_vessel_context";

        // Entity types of enumerate that hold only shared records and the person's own settings.
        private static readonly HashSet<string> _SharedEntityTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "employees", "employee", "employee_revisions", "employee_revision", "memories", "memory", "pipelines", "pipeline",
            "playbooks", "playbook", "prompt_templates", "prompt_template", "templates", "template", "skills", "skill"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the caller is the employee of a mission.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>True for a call made with a mission's run token.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public static bool IsMissionRun(AuthContext caller)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            return !String.IsNullOrEmpty(caller.MissionId);
        }

        /// <summary>
        /// Whether a tool reads records that the scope of a mission's run does not confine, so that the run may not call it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="toolName">Tool.</param>
        /// <param name="dutyTools">What the duty of the run's stage gives it (<see cref="DutyToolsAsync"/>).</param>
        /// <returns>True for a read that is refused.</returns>
        /// <exception cref="ArgumentNullException">Caller or dutyTools is null.</exception>
        public static bool IsReadOutsideRun(AuthContext caller, string toolName, IReadOnlyList<string> dutyTools)
        {
            if (dutyTools == null) throw new ArgumentNullException(nameof(dutyTools));
            return IsMissionRun(caller) && !ReadTools.Contains(toolName, StringComparer.Ordinal) && !dutyTools.Contains(toolName, StringComparer.Ordinal)
                && McpToolAuthorizationRegistry.GetOrDefault(toolName).ActionClass == ToolActionClassEnum.Read;
        }

        /// <summary>
        /// The tools that the duty of a mission's stage names in <see cref="DutyCatalog"/>, such as <c>check_published</c> of a
        /// Release stage. They are open to that stage and to no other mission.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="caller">Caller.</param>
        /// <returns>The tools; empty for a caller that is no mission's run.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<IReadOnlyList<string>> DutyToolsAsync(DatabaseDriver database, AuthContext caller)
        {
            Mission? own = await ReadOwnMissionAsync(database, caller).ConfigureAwait(false);
            return own == null ? Array.Empty<string>() : DutyCatalog.For(DutyResolver.OfOrBuild(own)).ToolScope;
        }

        /// <summary>
        /// Whether a mission's employee may call a tool that its role alone would not allow: only
        /// <c>update_vessel_context</c>, which <see cref="McpCallerScope.ReadVesselAsync"/> then confines to its own vessel.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="toolName">Tool name.</param>
        /// <returns>True when allowed.</returns>
        public static bool Grants(AuthContext caller, string toolName)
        {
            return IsMissionRun(caller) && String.Equals(toolName, UpdateVesselContextTool, StringComparison.Ordinal);
        }

        /// <summary>
        /// Why a run may not call a tool, or null when it may (or when the caller is no run).
        /// </summary>
        /// <param name="freezes">Freeze gate.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="toolName">Tool name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="database">Database driver, to find a shadow run and the duty of the stage; null skips both.</param>
        /// <returns>The refusal, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when freezes or caller is null.</exception>
        public static async Task<McpToolError?> FindRefusalAsync(IFreezeGate freezes, AuthContext caller, string toolName, CancellationToken token = default, DatabaseDriver? database = null)
        {
            if (freezes == null) throw new ArgumentNullException(nameof(freezes));
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrEmpty(caller.RunTokenId)) return null;

            bool finishes = FinishTools.Contains(toolName, StringComparer.Ordinal);
            bool reads = IsMissionRun(caller) ? ReadTools.Contains(toolName, StringComparer.Ordinal) : AskToolPolicy.IsReadOnly(toolName);
            // The authority gate decides about every act. A read is confined here, because only these reads know the scope of a run.
            if (IsReadOutsideRun(caller, toolName, Array.Empty<string>())
                && (database == null || IsReadOutsideRun(caller, toolName, await DutyToolsAsync(database, caller).ConfigureAwait(false))))
                return McpToolError.Forbidden("A mission cannot call " + toolName + ". It may read its work, record what it learned and submit its result; put follow-up work in the result.");
            // What is left of a mission's reads comes from its duty, and stays open as every read does.
            reads = reads || (IsMissionRun(caller) && McpToolAuthorizationRegistry.GetOrDefault(toolName).ActionClass == ToolActionClassEnum.Read);
            if (finishes || reads) return null;

            // A turn without a conversation answers a consult: it reads, and may ask somebody else.
            if (database != null && !String.IsNullOrEmpty(caller.TurnId) && String.IsNullOrEmpty(caller.ConversationId) && toolName != ConsultTool
                && (await database.Turns.ReadAsync(caller.TurnId, token).ConfigureAwait(false))?.Kind == TurnKindEnum.Consult)
                return McpToolError.Forbidden("You are answering a consult, so you cannot call " + toolName + ". Read what you need and put the answer in your reply.", "ConsultReadOnly");

            // A shadow run replays past work against a draft revision: it reads and submits, and every writing tool is refused.
            if (database != null && IsMissionRun(caller))
            {
                Mission? own = await ReadOwnMissionAsync(database, caller).ConfigureAwait(false);
                if (own != null && own.IsEvaluation && !String.IsNullOrEmpty(own.VoyageId) && ShadowRuns.IsShadow(await database.Voyages.ReadAsync(own.VoyageId!, token).ConfigureAwait(false)))
                    return McpToolError.Forbidden("A shadow run cannot call " + toolName + ". It may read and submit its result; nothing it does is written.", "ShadowRun");
            }

            if (toolName == SaveTool) return null;

            // A freeze that cancels running work has already ended the run; any other one lets it finish what it has in hand.
            FreezeHold? hold = await freezes.FindHoldAsync(caller.TenantId ?? Constants.DefaultTenantId, caller.EmployeeId, caller.LineageId, token).ConfigureAwait(false);
            return hold == null ? null : McpToolError.Forbidden("A freeze is on, so " + toolName + " is refused. Finish the work in hand and submit it." + (String.IsNullOrWhiteSpace(hold.Reason) ? String.Empty : " Reason: " + hold.Reason), RunTokenResolution.FrozenCode);
        }

        /// <summary>
        /// Whether a mission is in view of a mission's employee: its own, one of its voyage, one that it asked for, or one given
        /// to itself or to an employee below it. The mission always belongs to the person the run works for.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="caller">Caller, with a mission's run token.</param>
        /// <param name="mission">Mission.</param>
        /// <returns>True when it is in view.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<bool> CanSeeMissionAsync(DatabaseDriver database, AuthContext caller, Mission mission)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (!McpCallerScope.CanAccess(caller, mission.TenantId, mission.UserId)) return false;
            if (String.Equals(mission.Id, caller.MissionId, StringComparison.Ordinal)) return true;
            Mission? own = await ReadOwnMissionAsync(database, caller).ConfigureAwait(false);
            if (own == null) return false;
            if (!String.IsNullOrEmpty(own.VoyageId) && String.Equals(own.VoyageId, mission.VoyageId, StringComparison.Ordinal)) return true;
            if (AskedFor(caller, mission.RequestedByEmployeeId)) return true;
            if (String.IsNullOrEmpty(caller.EmployeeId) || String.IsNullOrEmpty(mission.EmployeeId)) return false;
            if (String.Equals(mission.EmployeeId, caller.EmployeeId, StringComparison.Ordinal)) return true;
            List<Employee> chain = await database.Employees.EnumerateChainAsync(caller.TenantId!, mission.EmployeeId!).ConfigureAwait(false);
            return chain.Any(e => String.Equals(e.Id, caller.EmployeeId, StringComparison.Ordinal));
        }

        /// <summary>
        /// Whether the employee of a run asked for a piece of work.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="requestedByEmployeeId">Employee that asked for the work, or null.</param>
        /// <returns>True when it is the caller's employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public static bool AskedFor(AuthContext caller, string? requestedByEmployeeId)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            return !String.IsNullOrEmpty(requestedByEmployeeId) && String.Equals(requestedByEmployeeId, caller.EmployeeId, StringComparison.Ordinal);
        }

        /// <summary>
        /// The mission a run token belongs to.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="caller">Caller.</param>
        /// <returns>The mission, or null when the caller is no mission's employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<Mission?> ReadOwnMissionAsync(DatabaseDriver database, AuthContext caller)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (!IsMissionRun(caller) || String.IsNullOrEmpty(caller.TenantId)) return null;
            return await database.Missions.ReadAsync(caller.TenantId!, caller.MissionId!).ConfigureAwait(false);
        }

        /// <summary>
        /// Keep an <c>enumerate</c> call of a mission's employee to what it may see: shared records, and the missions of its
        /// own voyage.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="entityType">Entity type asked for.</param>
        /// <param name="query">Query; its voyage is set for missions.</param>
        /// <returns>The refusal, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        public static async Task<McpToolError?> ConfineEnumerationAsync(DatabaseDriver database, AuthContext caller, string? entityType, EnumerationQuery query)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            if (!IsMissionRun(caller)) return null;
            string type = (entityType ?? String.Empty).Trim();
            if (_SharedEntityTypes.Contains(type)) return null;
            // enumerate keeps a mission's employee to its own wakes.
            if (!String.IsNullOrEmpty(caller.EmployeeId) && (String.Equals(type, "wakes", StringComparison.OrdinalIgnoreCase) || String.Equals(type, "wake", StringComparison.OrdinalIgnoreCase))) return null;
            if (!String.Equals(type, "missions", StringComparison.OrdinalIgnoreCase) && !String.Equals(type, "mission", StringComparison.OrdinalIgnoreCase))
                return McpToolError.Forbidden("A mission cannot list " + (type.Length > 0 ? type : "records") + ". It may list missions (those of its voyage), employees, employee_revisions, memories, pipelines, playbooks, prompt_templates, skills and wakes (its own).");

            Mission? own = await ReadOwnMissionAsync(database, caller).ConfigureAwait(false);
            if (own == null || String.IsNullOrEmpty(own.VoyageId))
                return McpToolError.Forbidden("This mission has no voyage whose missions it could list. Read a mission by id with mission_status.");
            if (!String.IsNullOrEmpty(query.VoyageId) && !String.Equals(query.VoyageId, own.VoyageId, StringComparison.Ordinal))
                return McpToolError.NotFound("Voyage not found");
            query.VoyageId = own.VoyageId;
            return null;
        }

        #endregion
    }
}

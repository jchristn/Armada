namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Concurrent;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Server.Mcp.Tools;
    using Armada.Server.References;

    /// <summary>
    /// The one check in front of every MCP tool: it asks <see cref="AuthorityService"/> about the caller
    /// of each call and refuses what the answer does not allow. Thread safe.
    /// </summary>
    public sealed class McpAuthorityGate
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly AuthorityService _Authority;
        private readonly BodyReferenceGuard _References;
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _Dispatching = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.Ordinal);

        #endregion

        #region Public-Members

        /// <summary>
        /// The arguments each tool takes, so that a place is read only from an argument the tool reads too. Null checks none.
        /// </summary>
        public McpToolCallAdapter? Arguments { get; set; } = null;

        /// <summary>
        /// Takes the calls of a run as signs of life. Null in fixtures that have none.
        /// </summary>
        public RunHeartbeat? Heartbeat { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="authority">Authority service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public McpAuthorityGate(DatabaseDriver database, AuthorityService authority)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _References = new BodyReferenceGuard(database, new JsonSerializerOptions());
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Put the check in front of a tool.
        /// </summary>
        /// <param name="name">Tool name.</param>
        /// <param name="handler">The tool's handler.</param>
        /// <returns>The handler with the check. A refused call returns <see cref="McpToolError"/> with Forbidden and, where the
        /// refusal has one, its code and what is missing.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public Func<JsonElement?, Task<object>> Wrap(string name, Func<JsonElement?, Task<object>> handler)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            bool dispatches = McpToolAuthorizationRegistry.GetOrDefault(name).Authority == AuthorityKindEnum.Dispatch;
            return async (JsonElement? args) =>
            {
                AuthContext caller = McpToolHelpers.ResolveCallerContext();
                if (!dispatches || !DispatchTermsService.ActsAlone(caller)) return await CallAsync(caller, name, args, handler).ConfigureAwait(false);

                // A parallel limit counts stored work, so the calls of one employee that start work take turns. Otherwise two at
                // once would both find the last place free.
                SemaphoreSlim turn = _Dispatching.GetOrAdd(caller.EmployeeId ?? caller.MissionId ?? caller.RunTokenId ?? String.Empty, _ => new SemaphoreSlim(1, 1));
                await turn.WaitAsync(McpToolHelpers.CallToken).ConfigureAwait(false);
                try
                {
                    return await CallAsync(caller, name, args, handler).ConfigureAwait(false);
                }
                finally
                {
                    turn.Release();
                }
            };
        }

        #endregion

        #region Private-Methods

        private async Task<object> CallAsync(AuthContext caller, string name, JsonElement? args, Func<JsonElement?, Task<object>> handler)
        {
            if (Heartbeat != null) await Heartbeat.TouchAsync(caller, McpToolHelpers.CallToken).ConfigureAwait(false);
            VesselNameArgument vessel = await VesselNameArgument.ResolveAsync(_Database, caller, name, args, McpToolHelpers.CallToken).ConfigureAwait(false);
            if (vessel.Error != null) return vessel.Error;
            args = vessel.Args;
            AuthorityAct act = AuthorityAct.ForTool(name, args?.GetRawText());
            act.NamesUndeclared = Arguments != null && Arguments.NamesUndeclared(name, args);
            AuthorityDecision decision = await _Authority.EvaluateAsync(caller, act, McpToolHelpers.CallToken).ConfigureAwait(false);
            McpToolError? refused = await RefuseAsync(caller, act, decision, args).ConfigureAwait(false);
            if (refused != null)
            {
                AgentActScope.Refused(decision.Code);
                return refused;
            }

            NamedReference? named = await _References.FindRefusedAsync(caller, name, args?.GetRawText(), McpToolHelpers.CallToken).ConfigureAwait(false);
            if (named != null) return McpToolError.NotFound(named.Field + ": " + named.Kind + " " + named.Id + " was not found.");

            if (decision.ItemIds.Count > 0) AgentActScope.Allowed(decision.ItemIds[0]);
            object result = await handler(args).ConfigureAwait(false);

            // A permission prompt can wait for minutes, and the run goes on only now.
            if (Heartbeat != null) await Heartbeat.TouchAsync(caller, McpToolHelpers.CallToken).ConfigureAwait(false);

            // An inbox answer is carried out by the tool of its kind, which passes here again and records the use.
            if (decision.LentKind.HasValue && name != McpInboxTools.AnswerTool && !(result is McpToolError)) await _Authority.Lending.RecordUseAsync(caller, act, decision.LentKind.Value).ConfigureAwait(false);
            return result;
        }

        private async Task<McpToolError?> RefuseAsync(AuthContext caller, AuthorityAct act, AuthorityDecision decision, JsonElement? args)
        {
            AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(act.Name);
            if (decision.Reason == AuthorityReasonEnum.RoleRequired) return RoleRequired(act.Name, requirement.Level);

            // A tool of the duty that needs more than sign-in is the vessel context. The tool reads the vessel in the scope of the
            // run, which is the vessel of its own mission.
            if (decision.Reason == AuthorityReasonEnum.DutyTool && requirement.Level != PermissionLevel.Authenticated)
                return McpRunScope.Grants(caller, act.Name) ? null : RoleRequired(act.Name, requirement.Level);
            if (decision.IsAllowed) return null;
            McpToolError error = McpToolError.Forbidden(decision.Message, decision.Code);
            error.Authority = AuthorityErrorDetail.From(decision);
            return error;
        }

        private static McpToolError RoleRequired(string name, PermissionLevel level)
        {
            string needed = level == PermissionLevel.AdminOnly ? "an admin credential" : level == PermissionLevel.TenantAdmin ? "a tenant admin or admin credential" : "an authenticated caller";
            return McpToolError.Forbidden("Tool " + name + " requires " + needed + ".");
        }

        #endregion
    }
}

namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// MCP tools that move, retune and try employees. Refusals carry their code: Locked, EvidenceRequired, TrialRequired,
    /// ShadowUnsupported, Cycle, TooManyReports, GuardTripped and others. Restoring, locking and approving an evaluation set
    /// are a signed-in person's acts, which MCP carries no session for: they are on REST, the CLI and the socket.
    /// </summary>
    public static class McpOrganizationChangeTools
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        private static readonly object _EmployeeId = new { type = "string", description = "Employee ID (emp_ prefix)" };
        private static readonly object _Reason = new { type = "string", description = "Why" };
        private static readonly object _Text = new { type = "string" };
        private static readonly object _Strings = new { type = "array", items = new { type = "string" } };
        private static readonly object _Options = new
        {
            type = "object",
            description = "Kind (Trial or Shadow), SharePercent (default 20), WindowMissions (default 10), MaxHours (default 168), ReplayCount (default 10, at most 20), MissionIds, PackId"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Registration delegate.</param>
        /// <param name="tree">Moves, retirements and restorations.</param>
        /// <param name="retunes">Retunes and locks.</param>
        /// <param name="trials">Trials, shadow runs and evaluation sets.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, TreeOperationService tree, RetuneService retunes, TrialService trials)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(tree);
            ArgumentNullException.ThrowIfNull(retunes);
            ArgumentNullException.ThrowIfNull(trials);
            object move = new
            {
                type = "object",
                properties = new { employeeId = _EmployeeId, managerId = new { type = "string", description = "New manager; leave out to make a root (a person's act)" }, ownerUserId = _Text, reason = _Reason },
                required = new[] { "employeeId" }
            };
            object retire = new
            {
                type = "object",
                properties = new { employeeId = _EmployeeId, successorId = new { type = "string", description = "Employee that takes the direct reports; by default the manager" }, reason = _Reason },
                required = new[] { "employeeId" }
            };
            object retune = new
            {
                type = "object",
                properties = new
                {
                    employeeId = _EmployeeId,
                    promptTemplateName = _Text,
                    instructions = new { type = "string", description = "The whole text of new instructions. It replaces the text in use, the brief of the duty included, so start from Before in the preview's diff" },
                    additionalInstructions = new { type = "string", description = "Instructions added on the vessel or fleet named" },
                    duties = _Strings,
                    routing = new { type = "object", description = "DefaultCaptainId, CaptainPriorities, Ladder, SelectionStrategy, PriorityAvailability, PriorityExhaustion, FirstResponseTimeoutMs, StageBudgetMinutes, OverrunAction" },
                    turnSettings = new { type = "object", description = "HistoryTurns, TurnTimeoutMinutes, NarrationTimeoutSeconds: the limits of its turns and wakes (WakeTuning)" },
                    skillIds = _Strings,
                    vesselId = _Text,
                    fleetId = _Text,
                    reason = _Reason,
                    evidence = new { type = "array", items = new { type = "string" }, description = "Missions (msn_), stage outcomes (sto_) or memories (mem_) of the employee, or retrospectives (rtp_) of lineages it worked in; required for a self-initiated retune" },
                    confirmationMessageId = new { type = "string", description = "The message (amg_) in this conversation in which a person accepted the diff you showed. Find it with enumerate, entityType conversation_messages" },
                    trial = _Options
                },
                required = new[] { "employeeId" }
            };

            register("preview_move",
                "Show what moving an employee would do: where it goes, how many move with it, the authority they would lose, and why it would be refused. Changes nothing.",
                move, async args => await tree.PreviewMoveAsync(Caller(), Id(Read(args)), Move(Read(args)), McpToolHelpers.CallToken).ConfigureAwait(false));

            register("move_employee",
                "Move an employee, with everyone below it, under another manager. An agent moves only within its own subtree. Authority passed down by a manager that no longer stands above its holder is revoked.",
                move, async args => await tree.MoveAsync(Caller(), Id(Read(args)), Move(Read(args)), McpToolHelpers.CallToken).ConfigureAwait(false));

            register("preview_retire",
                "Show what retiring an employee would do: who takes its direct reports, the work and inbox items it holds, and the authority that stops with it. Changes nothing.",
                retire, async args =>
                {
                    OrganizationChangeToolArgs request = Read(args);
                    return await tree.PreviewRetireAsync(Caller(), Id(request), new RetireRequest { SuccessorId = request.SuccessorId, Reason = request.Reason }, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("preview_retune",
                "Show what a retune would do: classes, diff, the origin the server derives, evidence found, locked fields, an earlier revision it brings back, its effect and refusals. Changes nothing.",
                retune, async args =>
                {
                    OrganizationChangeToolArgs request = Read(args);
                    return await retunes.PreviewAsync(Caller(), Id(request), request.ToRetune(), McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("retune_employee",
                "Change the instructions, skills, duties, routing or turn settings of an employee below you. Routing that names a captain, login, runtime or model also needs ChooseCaptain. A self-initiated retune cites evidence and is limited by the retune guards; one a person accepted cites confirmationMessageId. With trial it is tried first; with vesselId or fleetId it is written as a project override.",
                retune, async args =>
                {
                    OrganizationChangeToolArgs request = Read(args);
                    return await retunes.RetuneAsync(Caller(), Id(request), request.ToRetune(), McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("start_trial",
                "Try a draft revision of an employee: a trial on a share of its real missions, or a shadow run that replays its finished missions read only.",
                new { type = "object", properties = new { employeeId = _EmployeeId, revisionNumber = new { type = "integer" }, options = _Options, reason = _Reason }, required = new[] { "employeeId", "revisionNumber" } },
                async args =>
                {
                    OrganizationChangeToolArgs request = Read(args);
                    TrialStartRequest start = new TrialStartRequest { RevisionNumber = request.RevisionNumber ?? 0, Options = request.Options ?? new RetuneTrialOptions(), Reason = request.Reason };
                    return await trials.StartAsync(Caller(), Id(request), start, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("stop_trial",
                "Stop a trial or shadow run early. Its revision is rolled back. A person, or a manager above the employee.",
                new { type = "object", properties = new { trialId = new { type = "string", description = "Trial ID (trl_ prefix)" }, reason = _Reason }, required = new[] { "trialId" } },
                async args =>
                {
                    OrganizationChangeToolArgs request = Read(args);
                    return await trials.StopAsync(Caller(), request.TrialId ?? "", new TrialStopRequest { Reason = request.Reason }, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("get_trial",
                "Read a trial or shadow run with its counts, outcome and summary.",
                new { type = "object", properties = new { trialId = new { type = "string", description = "Trial ID (trl_ prefix)" } }, required = new[] { "trialId" } },
                async args => await trials.ReadAsync(Caller(), Read(args).TrialId ?? "", McpToolHelpers.CallToken).ConfigureAwait(false));

        }

        #endregion

        #region Private-Methods

        private static AuthContext Caller()
        {
            return McpToolHelpers.ResolveCallerContext();
        }

        private static OrganizationChangeToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<OrganizationChangeToolArgs>(args.Value, _JsonOptions) ?? new OrganizationChangeToolArgs() : new OrganizationChangeToolArgs();
        }

        private static string Id(OrganizationChangeToolArgs request)
        {
            return String.IsNullOrWhiteSpace(request.EmployeeId) ? throw new ArgumentException("employeeId is required.") : request.EmployeeId;
        }

        private static MoveRequest Move(OrganizationChangeToolArgs request)
        {
            return new MoveRequest { ManagerId = request.ManagerId, OwnerUserId = request.OwnerUserId, Reason = request.Reason };
        }

        #endregion
    }
}

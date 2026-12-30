namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The acts that stay with a person, with the routes, tools and commands that perform them. Both authorization
    /// registries read it, and AuthorityService refuses these acts to every caller that is not a person's session, but for the
    /// approvals a person lent to a harness token. A WebSocket command that maps to a route needs no row of its own, because it
    /// runs as that route. An act of a later item is listed with the item, which adds its operations. An act that only a stored
    /// record tells apart (the release of a freeze that a guard placed) names the service method that refuses it.
    /// </summary>
    public static class PersonOnlyActs
    {
        #region Public-Members

        /// <summary>
        /// The rows.
        /// </summary>
        public static IReadOnlyList<PersonOnlyAct> Rows
        {
            get { return _Rows; }
        }

        #endregion

        #region Private-Members

        private static readonly IReadOnlyList<PersonOnlyAct> _Rows = Build();
        private static readonly Dictionary<string, List<PersonOnlyOperation>> _ByOperation = Index();
        private static readonly IReadOnlyList<PersonOnlyOperation> _None = Array.Empty<PersonOnlyOperation>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The person-only operations behind a route template.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">Route template.</param>
        /// <returns>The operations, empty when the route performs none.</returns>
        public static IReadOnlyList<PersonOnlyOperation> ForRoute(string method, string template)
        {
            return Find(PersonOnlySurfaceEnum.Route, (method ?? String.Empty).ToUpperInvariant() + " " + template);
        }

        /// <summary>
        /// The person-only operations behind an MCP tool.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <returns>The operations, empty when the tool performs none.</returns>
        public static IReadOnlyList<PersonOnlyOperation> ForTool(string toolName)
        {
            return Find(PersonOnlySurfaceEnum.Tool, toolName);
        }

        /// <summary>
        /// The person-only operations behind a WebSocket command that has no route.
        /// </summary>
        /// <param name="command">Command name.</param>
        /// <returns>The operations, empty when the command performs none.</returns>
        public static IReadOnlyList<PersonOnlyOperation> ForCommand(string command)
        {
            return Find(PersonOnlySurfaceEnum.Command, command);
        }

        /// <summary>
        /// The act that a call with these arguments performs. When it performs several, one that cannot be lent wins.
        /// </summary>
        /// <param name="operations">Operations of the route, tool or command.</param>
        /// <param name="json">Body or arguments as JSON text, or null.</param>
        /// <returns>The act, or null when anyone with the permission may make the call.</returns>
        /// <exception cref="ArgumentNullException">Thrown when operations is null.</exception>
        public static PersonOnlyAct? Match(IReadOnlyList<PersonOnlyOperation> operations, string? json)
        {
            if (operations == null) throw new ArgumentNullException(nameof(operations));
            if (operations.Count == 0) return null;
            return operations.Where(o => o.AppliesTo(json)).Select(o => o.Act).OrderBy(a => a.LendableKind.HasValue).FirstOrDefault();
        }

        #endregion

        #region Private-Methods

        private static IReadOnlyList<PersonOnlyOperation> Find(PersonOnlySurfaceEnum surface, string? name)
        {
            return !String.IsNullOrEmpty(name) && _ByOperation.TryGetValue(surface + " " + name, out List<PersonOnlyOperation>? found) ? found : _None;
        }

        private static Dictionary<string, List<PersonOnlyOperation>> Index()
        {
            return _Rows.SelectMany(a => a.Operations).GroupBy(o => o.Surface + " " + o.Name, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        }

        private static PersonOnlyAct Act(PersonOnlyAreaEnum area, string name, string description, bool needsElevation = false, string? arrivesWith = null)
        {
            return new PersonOnlyAct(area, name, description) { NeedsElevation = needsElevation, ArrivesWith = arrivesWith };
        }

        private static PersonOnlyAct Lendable(LendableApprovalEnum kind, string name, string description)
        {
            return new PersonOnlyAct(PersonOnlyAreaEnum.Approvals, name, description) { LendableKind = kind };
        }

        private static Func<PersonOnlyArguments, bool> Decides(string decision)
        {
            return a => Same(a.Decision, decision);
        }

        private static IEnumerable<InboxOption> OptionsOf(PersonOnlyArguments a)
        {
            IReadOnlyList<InboxKind> kinds = String.IsNullOrEmpty(a.ItemId) ? InboxKindCatalog.All : InboxKindCatalog.ForId(a.ItemId);
            return kinds.Select(k => k.Find(a.Option)).OfType<InboxOption>();
        }

        private static Func<PersonOnlyArguments, bool> Answers(LendableApprovalEnum kind)
        {
            return a => OptionsOf(a).Any(o => o.LendableKind == kind);
        }

        private static Func<PersonOnlyArguments, bool> Answers(string option)
        {
            return a => OptionsOf(a).Any(o => o.Name == option);
        }

        private static Func<PersonOnlyArguments, bool> AnswersWith(params string[] tools)
        {
            return a => OptionsOf(a).Any(o => tools.Contains(o.Tool));
        }

        private static bool Same(string? value, string name)
        {
            return String.Equals(value?.Trim(), name, StringComparison.OrdinalIgnoreCase);
        }

        // A policy that is not one of the two that ask or refuse lets commands run, and so does a number or a wrong name.
        private static bool RunsWithoutAsking(PersonOnlyArguments a)
        {
            return RunsWithoutAsking(a.Policy);
        }

        private static bool RunsWithoutAsking(string? policy)
        {
            return !String.IsNullOrWhiteSpace(policy) && !Same(policy, nameof(CliPermissionPolicyEnum.Refuse)) && !Same(policy, nameof(CliPermissionPolicyEnum.ApproveInArmada));
        }

        private static bool OverridesCommand(PersonOnlyArguments a)
        {
            return !String.IsNullOrWhiteSpace(a.CommandOverride);
        }

        private static bool OpensConversation(PersonOnlyArguments a)
        {
            return RunsWithoutAsking(a.CliPermissionPolicy);
        }

        private static bool AllowsCommands(PersonOnlyArguments a)
        {
            return !Same(a.Action, nameof(CliPermissionRuleActionEnum.Deny));
        }

        private static bool ChangesSomething(PersonOnlyArguments a)
        {
            return a.DryRun != true;
        }

        private static bool UnknownDecision(PersonOnlyArguments a)
        {
            return !Same(a.Decision, nameof(CliPermissionDecisionEnum.Deny)) && !Same(a.Decision, nameof(CliPermissionDecisionEnum.AllowOnce)) && !Same(a.Decision, nameof(CliPermissionDecisionEnum.AllowForConversation));
        }

        private static IReadOnlyList<PersonOnlyAct> Build()
        {
            const string decideRoute = "POST /api/v1/cli-permissions/requests/{id}/decide";
            const string decideTool = "decide_cli_permission_request";
            const string answerRoute = "POST /api/v1/inbox/{id}/answer";
            const string answerTool = "answer_inbox_item";
            const PersonOnlyAreaEnum approvals = PersonOnlyAreaEnum.Approvals;
            const PersonOnlyAreaEnum versions = PersonOnlyAreaEnum.Versions;
            const PersonOnlyAreaEnum authority = PersonOnlyAreaEnum.Authority;
            const PersonOnlyAreaEnum identity = PersonOnlyAreaEnum.Identity;
            const PersonOnlyAreaEnum secrets = PersonOnlyAreaEnum.Secrets;
            const PersonOnlyAreaEnum guards = PersonOnlyAreaEnum.Guards;
            const PersonOnlyAreaEnum outside = PersonOnlyAreaEnum.Outside;

            return new List<PersonOnlyAct>
            {
                // Approvals
                Lendable(LendableApprovalEnum.Proposal, "ApproveProposal", "Approve a proposal for one act.")
                    .Route("POST /api/v1/conversations/{id}/proposals/{pid}/approve").Tool("approve_proposal")
                    .Route(answerRoute, Answers(LendableApprovalEnum.Proposal)).Tool(answerTool, Answers(LendableApprovalEnum.Proposal)),
                Lendable(LendableApprovalEnum.Deployment, "ApproveDeployment", "Approve a deployment.")
                    .Route("POST /api/v1/deployments/{id}/approve").Tool("approve_deployment")
                    .Route(answerRoute, Answers(LendableApprovalEnum.Deployment)).Tool(answerTool, Answers(LendableApprovalEnum.Deployment)),
                Lendable(LendableApprovalEnum.MissionReview, "ApproveMissionReview", "Approve the review of a mission.")
                    .Route("POST /api/v1/missions/{id}/review/approve").Tool("approve_mission_review")
                    .Route(answerRoute, Answers(LendableApprovalEnum.MissionReview)).Tool(answerTool, Answers(LendableApprovalEnum.MissionReview)),
                Lendable(LendableApprovalEnum.CommandRequest, "AllowCommandOnce", "Allow one call that a command permission request asks for.")
                    .Route(decideRoute, Decides(nameof(CliPermissionDecisionEnum.AllowOnce))).Tool(decideTool, Decides(nameof(CliPermissionDecisionEnum.AllowOnce)))
                    .Route(answerRoute, Answers(LendableApprovalEnum.CommandRequest)).Tool(answerTool, Answers(LendableApprovalEnum.CommandRequest)),
                Act(approvals, "SettlePropagation", "Say that the repositories a release left for a person are taken care of.")
                    .Route("POST /api/v1/propagations/{id}/settle"),
                Act(approvals, "UndeclaredAnswer", "Give an inbox item an answer that its kind does not declare.")
                    .Route(answerRoute, a => !OptionsOf(a).Any()).Tool(answerTool, a => !OptionsOf(a).Any()),
                new PersonOnlyAct(approvals, "AnswerForPerson", "Answer an escalation or decide a dispute that reached a person.")
                    {
                        CheckedIn = nameof(ManagerEscalationService) + "." + nameof(ManagerEscalationService.AnswerAsync) + ", " + nameof(DisputeService) + "." + nameof(DisputeService.DecideAsync)
                    }
                    .Route(answerRoute, AnswersWith("answer_escalation", "decide_dispute")).Tool(answerTool, AnswersWith("answer_escalation", "decide_dispute")),
                Act(approvals, "AnswerQuestions", "Answer or dismiss the questions an employee asked in a conversation.")
                    .Route("POST /api/v1/conversations/{id}/questions/{questionSetId}/answer").Route("POST /api/v1/conversations/{id}/questions/{questionSetId}/dismiss"),
                Act(approvals, "AllowConversation", "Let a whole conversation act or run commands without asking.")
                    .Route(decideRoute, Decides(nameof(CliPermissionDecisionEnum.AllowForConversation))).Tool(decideTool, Decides(nameof(CliPermissionDecisionEnum.AllowForConversation)))
                    .Route("PUT /api/v1/conversations/{id}", OpensConversation)
                    .Tool("update_conversation", OpensConversation)
                    .Route(answerRoute, Answers("allow_for_conversation")).Tool(answerTool, Answers("allow_for_conversation")),
                // A standing approval answers employees' proposals for commands on hosts (O-26) in the person's name from now on, so
                // turning one on is held like running such a command now. Revoking one stays with the role.
                new PersonOnlyAct(approvals, "StandingApproval", "Turn on a standing approval that approves at once the proposals of employees to store a command, run a check with a command of its own, or run a fleet action that runs a command.")
                    {
                        NeedsElevation = true,
                        StaysAtAdmiral = true
                    }
                    .Route("POST /api/v1/standing-approvals"),

                // Versions and releases
                Act(versions, "ApproveVersion", "Approve the version of a release.", true).Route("POST /api/v1/release-approvals/{id}/approve"),
                Act(versions, "DeclarePushLost", "Declare the push of a release lost.", true).Route("POST /api/v1/release-approvals/{id}/approve"),
                Act(versions, "ApproveObjectiveVersion", "Let the work of an objective write a version number.", true).Route("POST /api/v1/objectives/{id}/versions"),
                Act(versions, "ChangeVersion", "Change a version number.").Route("PUT /api/v1/releases/{id}", a => !String.IsNullOrWhiteSpace(a.Version)),
                Act(versions, "WithdrawRelease", "Withdraw a published release.", true).Route("POST /api/v1/release-approvals/{id}/approve"),

                // Authority
                Act(authority, "GrantAuthority", "Give an employee an authority.", true).Route("POST /api/v1/employees/{id}/authority")
                    .Route("POST /api/v1/executives", a => a.GivesAuthority)
                    .Route(answerRoute, Answers(InboxKindCatalog.ApproveAndAllow)).Tool(answerTool, Answers(InboxKindCatalog.ApproveAndAllow)),
                Act(authority, "ChangeOwner", "Change the person an employee answers to.")
                    .Route("PUT /api/v1/employees/{id}", a => a.OwnerUserId != null).Tool("update_employee", a => a.OwnerUserId != null)
                    .Route("PUT /api/v1/executives/{id}", a => a.OwnerUserId != null || a.MovesEmployee),
                Act(authority, "CreateExecutive", "Create an executive, or change who belongs to its office.")
                    .Route("POST /api/v1/executives")
                    .Route("PUT /api/v1/executives/{id}/members/{userId}").Route("DELETE /api/v1/executives/{id}/members/{userId}"),
                Act(authority, "LockDefinition", "Lock or unlock a definition.").Route("PUT /api/v1/employees/{id}/locks").Route("DELETE /api/v1/employees/{id}/locks"),
                Act(authority, "RestoreEmployee", "Restore a retired employee.").Route("POST /api/v1/employees/{id}/restore"),
                Act(authority, "ApplyManifest", "Apply an organization manifest that grants the authority it asks for.", true)
                    .Route("POST /api/v1/organization/manifest/apply", a => a.GrantAuthority == true).Tool("apply_manifest", a => a.GrantAuthority == true),
                Act(authority, "RevertManifest", "Revert an organization manifest apply.")
                    .Route("POST /api/v1/organization/manifest/applies/{id}/revert"),
                Act(authority, "AdoptCompanyStructure", "Reorganize the built-in employees into the company structure. An employee's call becomes a proposal.")
                    .Route("POST /api/v1/organization/company-structure/adopt", ChangesSomething).Tool("adopt_company_structure", ChangesSomething),
                Act(authority, "WriteTrigger", "Create, change, test or delete a trigger: what it starts runs with part of an employee's authority. An employee's tool call becomes a proposal (no authority kind covers it).")
                    .Route("POST /api/v1/triggers").Route("PUT /api/v1/triggers/{id}").Route("DELETE /api/v1/triggers/{id}").Route("POST /api/v1/triggers/{id}/test"),
                Act(outside, "ConnectChat", "Connect Slack or Teams, change or delete a connection, or change its credentials.")
                    .Route("POST /api/v1/chat/connections").Route("PUT /api/v1/chat/connections/{id}").Route("DELETE /api/v1/chat/connections/{id}"),
                Act(outside, "LinkChatChannel", "Link a chat channel, change, test or delete a link: it opens Armada to the people of the channel.")
                    .Route("POST /api/v1/chat/links").Route("PUT /api/v1/chat/links/{id}").Route("DELETE /api/v1/chat/links/{id}").Route("POST /api/v1/chat/links/{id}/test"),
                Act(outside, "LinkChatAccount", "Link one's own chat account, which then acts as that person.")
                    .Route("POST /api/v1/chat/connections/{id}/link-code"),
                Act(authority, "StandingCommandRule", "Store a standing rule that lets commands run without asking.")
                    .Route(decideRoute, UnknownDecision).Tool(decideTool, UnknownDecision)
                    .Route("POST /api/v1/cli-permissions/rules", AllowsCommands).Route("PUT /api/v1/cli-permissions/rules/{id}", AllowsCommands)
                    .Tool("create_cli_permission_rule", AllowsCommands).Tool("update_cli_permission_rule", AllowsCommands)
                    .Route("POST /api/v1/captains", a => RunsWithoutAsking(a.CliPermissionPolicy))
                    .Route("PUT /api/v1/captains/{id}/cli-permission-policy", RunsWithoutAsking).Tool("set_captain_cli_permission_policy", RunsWithoutAsking)
                    .Route("PUT /api/v1/employees/{id}/cli-permission-policy", RunsWithoutAsking).Tool("set_employee_cli_permission_policy", RunsWithoutAsking)
                    .Route(answerRoute, Answers("allow_and_remember")).Tool(answerTool, Answers("allow_and_remember"))
                    .Route("PUT /api/v1/settings", a => a.Permissions != null),
                Act(authority, "SetDetectionRate", "Set how many seeded defects a reviewer must catch.").Route("PUT /api/v1/settings", a => a.Verification != null),

                // Identity
                new PersonOnlyAct(identity, "CreateUser", "Create a user.") { NeedsElevation = true, AllowsProvisioning = true }
                    .Route("POST /api/v1/users").Route("POST /api/v1/tenants"),
                new PersonOnlyAct(identity, "ChangeUser", "Set the password, the email or the role of a user.") { NeedsElevation = true, AllowsProvisioning = true }
                    .Route("PUT /api/v1/users/{id}"),
                new PersonOnlyAct(identity, "ChangeOwnPassword", "Change one's own password, which takes the old one.") { TakesPassword = true }
                    .Route("PUT /api/v1/account/password"),
                new PersonOnlyAct(identity, "CreateToken", "Create a personal token.") { NeedsElevation = true, AllowsProvisioning = true }
                    .Route("POST /api/v1/credentials"),
                Act(identity, "CreateCredential", "Create or replace a credential or an enrollment code, or make a credential active again.", true)
                    .Route("PUT /api/v1/credentials/{id}", a => a.Active != false)
                    .Route("POST /api/v1/credentials/harbor").Route("POST /api/v1/credentials/harness").Route("POST /api/v1/credentials/provisioning")
                    .Route("POST /api/v1/credentials/enrollment-codes").Route("POST /api/v1/credentials/{id}/rotate")
                    .Route("POST /api/v1/credentials/rotate-issued-before-upgrade"),
                Act(identity, "ChangeSignIn", "Change a sign-in setting.", true).Route("PUT /api/v1/settings", a => a.RemoteControl != null),
                Act(identity, "RestoreBackup", "Restore a backup, or reset the server, which puts other users and credentials in place.", true)
                    .Route("POST /api/v1/restore").Route("POST /api/v1/server/reset").Command("restore"),

                // Secrets and tokens
                Act(secrets, "WriteSecret", "Create a secret or a grant, replace a value, or delete one.", true).Route("POST /api/v1/secrets").Route("PUT /api/v1/secrets/{id}").Route("DELETE /api/v1/secrets/{id}").Route("POST /api/v1/secret-grants"),
                Act(secrets, "RotateMasterKey", "Change the master key.", true).Route("POST /api/v1/vault/rotate-key"),
                Act(secrets, "RevealToken", "Reveal a bearer token.", true).Route("POST /api/v1/credentials/{id}/reveal"),
                Act(secrets, "LendApproval", "Give a token the right to approve.", true).Route("PUT /api/v1/credentials/{id}/approvals"),
                Act(secrets, "LendReveal", "Give a token the right to reveal.", true).Route("PUT /api/v1/credentials/{id}/reveal-scope"),
                // The black box keeps the diffs, output and logs of every tenant's failed work, and a login's captain gets the
                // host variables that the strip list leaves. Where they go is chosen like where a secret goes.
                Act(secrets, "ChangeRecordDestination", "Change where the black box keeps and sends the records of every tenant (its storage target and summary endpoint), or which host variables and key files reach a captain that runs under a login.", true)
                    .Route("PUT /api/v1/settings", a => a.BlackBox != null || a.RuntimeLogins != null),

                // Guards
                Act(guards, "ChangeGuards", "Change guard settings.").Route("PUT /api/v1/guards").Route("DELETE /api/v1/guards/{setting}"),
                Act(guards, "ChangeBudget", "Set or clear a budget, or change the prices that cost budgets measure (Weathertop).").Route("POST /api/v1/budgets").Route("DELETE /api/v1/budgets/{id}")
                    .Route("PUT /api/v1/settings", a => a.Weathertop != null),
                new PersonOnlyAct(guards, "ReleaseGuardFreeze", "Release the freeze of a guard.") { CheckedIn = nameof(FreezeService) + "." + nameof(FreezeService.SettleAsync) }
                    .Route(answerRoute, Answers("release")).Tool(answerTool, Answers("release")),
                new PersonOnlyAct(guards, "ExtendLineage", "Give a lineage that a guard froze a higher limit, or close it.") { CheckedIn = nameof(FreezeService) + "." + nameof(FreezeService.SettleAsync) }
                    .Route(answerRoute, Answers("raise_limit")).Tool(answerTool, Answers("raise_limit"))
                    .Route(answerRoute, Answers("close_lineage")).Tool(answerTool, Answers("close_lineage")),

                // Evaluation
                Act(PersonOnlyAreaEnum.Evaluation, "ApproveEvaluationSet", "Approve the evaluation set that gates a retune.").Route("PUT /api/v1/evaluation-sets/{packId}")
                    .Route("DELETE /api/v1/evaluation-sets/{packId}"),

                // The outside
                new PersonOnlyAct(outside, "RaiseExposure", "Raise the exposure of an employee.") { CheckedIn = nameof(EmployeeExposureService) + "." + nameof(EmployeeExposureService.SetAsync) },
                Act(outside, "RegisterPeer", "Register a peer, or change one, which may widen it.").Route("POST /api/v1/a2a/peers").Route("PUT /api/v1/a2a/peers/{id}"),
                Act(outside, "AcceptAgentCard", "Accept the changed Agent Card of a remote employee.").Route("POST /api/v1/remote-employees/{id}/accept-card"),

                // Commands on hosts (O-26). A command reads what the account of its host can read: a Harbor's credential and the
                // work sent to it, or on the Admiral host the database and the master key. Whether a retry or a fleet action
                // runs a chosen command only the stored record says, so their services refuse it with HostCommandRule.
                new PersonOnlyAct(PersonOnlyAreaEnum.Hosts, "RunHostCommand", "Run a command on a Harbor or on the Admiral's host: probe a Harbor, run a workspace command, run a check with a command override or run such a check again, run a fleet action that runs a command, or rebuild the Admiral from a source folder or its own vessel.")
                    {
                        NeedsElevation = true,
                        StaysAtAdmiral = true,
                        CheckedIn = nameof(CheckRunService) + "." + nameof(CheckRunService.RunAsync) + ", " + nameof(FleetActionService) + "." + nameof(FleetActionService.StartRunAsync)
                    }
                    .Route("POST /api/v1/harbors/{id}/probe").Route("POST /api/v1/workspace/vessels/{vesselId}/exec")
                    .Route("POST /api/v1/check-runs", OverridesCommand).Tool("run_check", OverridesCommand)
                    .Route("POST /api/v1/server/rebuild"),
                // A command that a record stores runs later, unattended, so the edit is held and the run is not. Whether an edit
                // sets a new command only the stored record says, so the services and handlers that write it refuse it.
                new PersonOnlyAct(PersonOnlyAreaEnum.Hosts, "StoreHostCommand", "Create or change a command that a record stores and Armada runs later on a host: a workflow profile's commands and those of its environments, a vessel's Definition of Done, Test, Lint and Audit commands, a fleet action's command or applicability check, a stdio tool server's command, a registry package's commands, a merge entry's test command, a battery pack's commands and the files of a pack that runs commands, the programs that mint and revoke a leased secret, or the vessel the Admiral rebuilds itself from.")
                    {
                        NeedsElevation = true,
                        StaysAtAdmiral = true,
                        CheckedIn = "WorkflowProfileAccessService.CreateAsync, WorkflowProfileAccessService.UpdateAsync, VesselRoutes and McpVesselTools, "
                            + nameof(FleetActionService) + "." + nameof(FleetActionService.CreateActionAsync) + ", " + nameof(FleetActionService) + "." + nameof(FleetActionService.UpdateActionAsync) + ", "
                            + nameof(ToolServerService) + "." + nameof(ToolServerService.CreateAsync) + ", " + nameof(ToolServerService) + "." + nameof(ToolServerService.UpdateAsync) + ", "
                            + "RegistryService.CreateAsync, RegistryService.UpdateAsync, MergeQueueRoutes and McpMergeQueueTools, "
                            + "BatteryPackAccessService.CreatePackAsync, BatteryPackAccessService.UpdatePackManifestAsync, BatteryPackAccessService.WritePackFileAsync, SecretRoutes"
                    }
                    .Route("PUT /api/v1/settings", a => a.SelfVesselId != null)
            }.AsReadOnly();
        }

        #endregion
    }
}

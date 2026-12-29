namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hiring;

    /// <summary>
    /// One record of every entity 2.0 added, written to the database of one tenant with a marker in its text, for tests that
    /// another tenant can neither read nor change. Not thread safe.
    /// </summary>
    public sealed class OrganizationSeed
    {
        #region Public-Members

        /// <summary>
        /// Text that every record carries.
        /// </summary>
        public string Marker { get; }

        /// <summary>
        /// Id of each record, by the name of its entity in lower case.
        /// </summary>
        public Dictionary<string, string> Ids { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Private-Members

        private readonly string _Tenant;
        private readonly string _User;
        private readonly string _Suffix = Guid.NewGuid().ToString("N").Substring(0, 8);

        #endregion

        #region Constructors-and-Factories

        private OrganizationSeed(string tenantId, string userId)
        {
            _Tenant = tenantId;
            _User = userId;
            Marker = "org-seed-marker-" + _Suffix;
        }

        /// <summary>
        /// Write the records.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <param name="tenantId">Tenant that owns the records.</param>
        /// <param name="userId">Person of that tenant.</param>
        /// <returns>The seed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when db is null.</exception>
        public static async Task<OrganizationSeed> CreateAsync(DatabaseDriver db, string tenantId, string userId)
        {
            ArgumentNullException.ThrowIfNull(db);
            OrganizationSeed seed = new OrganizationSeed(tenantId, userId);
            await seed.WorkAsync(db).ConfigureAwait(false);
            await seed.OrganizationAsync(db).ConfigureAwait(false);
            await seed.RecordsAsync(db).ConfigureAwait(false);
            await seed.OutsideAsync(db).ConfigureAwait(false);
            await seed.ReleaseAsync(db).ConfigureAwait(false);
            return seed;
        }

        #endregion

        #region Private-Methods

        private async Task WorkAsync(DatabaseDriver db)
        {
            Vessel vessel = await db.Vessels.CreateAsync(new Vessel("org-vessel-" + _Suffix, "https://example.invalid/" + _Suffix + ".git") { TenantId = _Tenant, UserId = _User, ProjectContext = Marker }).ConfigureAwait(false);
            Ids["vessel"] = vessel.Id;
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("org-voyage-" + _Suffix, Marker) { TenantId = _Tenant, UserId = _User }).ConfigureAwait(false);
            Ids["voyage"] = voyage.Id;
            Mission mission = await db.Missions.CreateAsync(new Mission("org-mission-" + _Suffix, Marker) { TenantId = _Tenant, UserId = _User, VesselId = vessel.Id, VoyageId = voyage.Id, Status = MissionStatusEnum.Failed }).ConfigureAwait(false);
            Ids["mission"] = mission.Id;
            Objective objective = await db.Objectives.CreateAsync(new Objective { TenantId = _Tenant, UserId = _User, Title = "org-objective-" + _Suffix, Description = Marker }).ConfigureAwait(false);
            Ids["objective"] = objective.Id;
            Conversation conversation = await db.Conversations.CreateAsync(new Conversation { TenantId = _Tenant, UserId = _User, VesselId = vessel.Id, Title = Marker }).ConfigureAwait(false);
            Ids["conversation"] = conversation.Id;
            Lineage lineage = new Lineage { TenantId = _Tenant, RootKind = LineageRootKindEnum.Person, RootReference = Marker };
            lineage.RootLineageId = lineage.Id;
            Ids["lineage"] = (await db.Lineages.CreateAsync(lineage).ConfigureAwait(false)).Id;
        }

        private async Task OrganizationAsync(DatabaseDriver db)
        {
            EmployeeService employees = new EmployeeService(db, new OrganizationTreeService(db));
            AuthContext admin = AuthContext.Authenticated(_Tenant, _User, false, true, "Test");
            Employee manager = (await employees.CreateAsync(admin, new Employee("org-manager-" + _Suffix, "employee.worker") { Description = Marker }).ConfigureAwait(false)).Employee!;
            EmployeeWriteResult hired = await employees.CreateAsync(admin, new Employee("org-employee-" + _Suffix, "employee.worker") { Description = Marker }).ConfigureAwait(false);
            Employee employee = hired.Employee!;
            Ids["employee"] = employee.Id;
            Ids["otheremployee"] = manager.Id;
            manager.HasOffice = true;
            await db.Employees.UpdateAsync(manager, null, null).ConfigureAwait(false);
            EmployeeRevision revision = (await db.EmployeeRevisions.ReadByNumberAsync(_Tenant, employee.Id, 1).ConfigureAwait(false))!;

            Ids["authorityitem"] = (await db.AuthorityItems.CreateAsync(new AuthorityItem { TenantId = _Tenant, EmployeeId = employee.Id, Kind = AuthorityKindEnum.Dispatch, GrantedByUserId = _User, Reason = Marker }).ConfigureAwait(false)).Id;
            Ids["template"] = (await db.EmployeeTemplates.CreateAsync(new EmployeeTemplate { TenantId = _Tenant, Name = "org-template-" + _Suffix, Title = Marker, Description = Marker, Instructions = Marker }).ConfigureAwait(false)).Id;
            Ids["connection"] = (await db.TeamConnections.CreateAsync(new TeamConnection { TenantId = _Tenant, FirstEmployeeId = employee.Id, SecondEmployeeId = manager.Id, Reason = Marker, CreatedByUserId = _User }).ConfigureAwait(false)).Id;
            Ids["skill"] = (await db.Skills.CreateAsync(new Skill { TenantId = _Tenant, UserId = _User, Scope = ScopeEnum.TenantWide, Name = "org-skill-" + _Suffix, Description = Marker, Content = Marker }).ConfigureAwait(false)).Id;
            Ids["memory"] = (await db.Memories.CreateAsync(new Memory { TenantId = _Tenant, UserId = _User, EmployeeId = employee.Id, Content = Marker }).ConfigureAwait(false)).Id;
            Ids["trial"] = (await db.RetuneTrials.CreateAsync(new RetuneTrial { TenantId = _Tenant, EmployeeId = employee.Id, Kind = RetuneTrialKindEnum.Trial, RevisionId = revision.Id, RevisionNumber = revision.Number, Summary = Marker, StartedByUserId = _User }).ConfigureAwait(false)).Id;
            Ids["apply"] = (await db.ManifestApplies.CreateAsync(new ManifestApply { TenantId = _Tenant, UserId = _User, ManifestName = Marker, ApiVersion = "armada/v1", ManifestHash = new string('a', 64), Reason = Marker }).ConfigureAwait(false)).Id;
            Ids["conversationfolder"] = (await db.ConversationFolders.CreateAsync(new ConversationFolder { TenantId = _Tenant, UserId = _User, EmployeeId = employee.Id, Name = Marker }).ConfigureAwait(false)).Id;
            Ids["hire"] = (await db.Proposals.CreateAsync(new Proposal { TenantId = _Tenant, UserId = _User, ConversationId = Ids["conversation"], EmployeeId = employee.Id, ToolName = HiringService.Tool, ArgumentsText = "{\"Name\":\"" + Marker + "\"}", SummaryText = Marker }).ConfigureAwait(false)).Id;
            Ids["budget"] = (await db.Budgets.CreateAsync(new Budget { TenantId = _Tenant, Scope = BudgetScopeEnum.Employee, ScopeId = employee.Id, Limit = 5, Reason = Marker, SetByUserId = _User }).ConfigureAwait(false)).Id;
            Ids["freeze"] = (await db.Freezes.CreateAsync(new Freeze { TenantId = _Tenant, Scope = FreezeScopeEnum.Employee, ScopeId = manager.Id, Reason = Marker, PlacedBy = FreezePlacerEnum.Person, PlacedByUserId = _User }).ConfigureAwait(false)).Id;
            await db.GuardEvents.CreateAsync(new GuardEvent { TenantId = _Tenant, Guard = GuardEnum.Headcount, Action = GuardActionEnum.Refuse, EmployeeId = employee.Id, Detail = Marker }).ConfigureAwait(false);

            StandingOrder order = new StandingOrder { TenantId = _Tenant, EmployeeId = employee.Id, RequestedByUserId = _User, State = StandingOrderStateEnum.Paused, PausedReason = Marker };
            order.Definition.Title = Marker;
            order.Definition.Objective = Marker;
            StandingOrderRevision first = new StandingOrderRevision { StandingOrderId = order.Id, Number = 1, TenantId = _Tenant, UserId = _User, Change = Marker, Definition = order.Definition };
            Ids["order"] = (await db.StandingOrders.CreateAsync(order, first).ConfigureAwait(false)).Id;
            Wake wake = new Wake { TenantId = _Tenant, StandingOrderId = order.Id, EmployeeId = employee.Id, DueUtc = DateTime.UtcNow, Source = WakeSourceEnum.Manual, State = WakeStateEnum.Ended, Summary = Marker, Note = Marker };
            await db.Wakes.TryClaimAsync(wake).ConfigureAwait(false);
            Ids["wake"] = wake.Id;
        }

        private async Task RecordsAsync(DatabaseDriver db)
        {
            string employee = Ids["employee"];
            AgentAct act = new AgentAct { TenantId = _Tenant, EmployeeId = employee, Tool = "dispatch", Summary = Marker, LineageId = Ids["lineage"] };
            await db.AgentActs.CreateAsync(new List<AgentAct> { act }).ConfigureAwait(false);
            Ids["act"] = act.Id;
            Ids["task"] = (await db.AgentTasks.CreateAsync(new AgentTask { TenantId = _Tenant, CallerKind = AgentTaskCallerKindEnum.Person, CallerUserId = _User, Title = Marker, Instructions = Marker, State = AgentTaskStateEnum.Working }, Marker).ConfigureAwait(false)).Id;
            Ids["consult"] = (await db.Consults.CreateAsync(new Consult { TenantId = _Tenant, AskerEmployeeId = Ids["otheremployee"], EmployeeId = employee, QuestionText = Marker }).ConfigureAwait(false)).Id;
            Escalation escalation = new Escalation { TenantId = _Tenant, Question = Marker, Context = Marker, Level = EscalationLevelEnum.Person, UserId = _User, QuestionKey = _Suffix };
            Ids["escalation"] = (await db.Escalations.CreateAsync(escalation, new EscalationStep { EscalationId = escalation.Id, TenantId = _Tenant, Sequence = 1, Text = Marker }).ConfigureAwait(false)).Id;
            Finding finding = new Finding { TenantId = _Tenant, SubjectKind = FindingSubjectKindEnum.Change, Scenario = Marker, RequiredFix = Marker, AuthorUserId = _User, AddresseeEmployeeId = employee, VesselId = Ids["vessel"] };
            await db.Findings.CreateAsync(finding, new FindingEvent { FindingId = finding.Id, TenantId = _Tenant, Sequence = 1, Act = FindingActEnum.Filed, Text = Marker }).ConfigureAwait(false);
            Ids["finding"] = finding.Id;
            Ids["dispute"] = (await db.Disputes.CreateAsync(new Dispute { Id = finding.Id, TenantId = _Tenant, Subject = Marker, Author = new DisputePosition { EmployeeId = employee, Text = Marker }, Addressee = new DisputePosition { EmployeeId = Ids["otheremployee"], Text = Marker }, Level = EscalationLevelEnum.Person, UserId = _User }).ConfigureAwait(false)).Id;
            Ids["report"] = (await db.Reports.CreateAsync(new Report { TenantId = _Tenant, EmployeeId = employee, Title = Marker, Body = Marker }).ConfigureAwait(false)).Id;
            MessageThread thread = await db.AgentMessages.CreateThreadAsync(new MessageThread { TenantId = _Tenant, Subject = Marker, CreatedByUserId = _User }).ConfigureAwait(false);
            Ids["thread"] = thread.Id;
            await db.AgentMessages.AppendAsync(new AgentMessage { TenantId = _Tenant, MessageThreadId = thread.Id, Sequence = 1, SenderUserId = _User, BodyText = Marker }).ConfigureAwait(false);
            Ids["handoff"] = (await db.HandoffArtifacts.CreateAsync(new HandoffArtifact { TenantId = _Tenant, UserId = _User, MissionId = Ids["mission"], VoyageId = Ids["voyage"], VesselId = Ids["vessel"], Output = Marker }).ConfigureAwait(false)).Id;
            byte[] content = System.Text.Encoding.UTF8.GetBytes(Marker);
            Ids["artifact"] = (await db.Artifacts.CreateAsync(new Artifact { TenantId = _Tenant, UserId = _User, Name = Marker + ".txt", SizeBytes = content.Length }, new List<ArtifactAttachment>(), content).ConfigureAwait(false)).Id;
            Ids["scratch"] = (await db.ScratchWorkspaces.CreateAsync(new ScratchWorkspace { TenantId = _Tenant, UserId = _User, Note = Marker }).ConfigureAwait(false)).Id;
        }

        private async Task OutsideAsync(DatabaseDriver db)
        {
            Secret secret = await db.VaultSecrets.CreateAsync(new Secret { TenantId = _Tenant, Name = "org-secret-" + _Suffix, Description = Marker, Provider = SecretProviderEnum.EnvironmentVariable, ReferenceKey = "ORG_KEY" }, null).ConfigureAwait(false);
            Ids["secret"] = secret.Id;
            Ids["grant"] = (await db.SecretGrants.CreateAsync(new SecretGrant { TenantId = _Tenant, SecretId = secret.Id, EmployeeId = Ids["employee"], VariableName = "ORG_KEY", KeyReach = Marker }).ConfigureAwait(false)).Id;
            await db.SecretUses.CreateAsync(new SecretUse { TenantId = _Tenant, GrantId = Ids["grant"], SecretId = secret.Id, SecretName = Marker, RunId = Ids["mission"] }).ConfigureAwait(false);
            Ids["toolserver"] = (await db.ToolServers.CreateAsync(new ToolServer { TenantId = _Tenant, Name = "org-tools-" + _Suffix, Description = Marker, Command = "org-tools" }).ConfigureAwait(false)).Id;
            Ids["endpoint"] = (await db.NotificationEndpoints.CreateAsync(new NotificationEndpoint { TenantId = _Tenant, Name = Marker, Url = "https://example.invalid/" + Marker, CreatedByUserId = _User }).ConfigureAwait(false)).Id;
            Ids["peer"] = (await db.A2APeers.CreateAsync(new A2APeer { TenantId = _Tenant, Name = "org-peer-" + _Suffix, Description = Marker, SecretId = secret.Id, CreatedByUserId = _User }).ConfigureAwait(false)).Id;
            Trigger trigger = await db.Triggers.CreateAsync(new Trigger { TenantId = _Tenant, Name = Marker, Kind = TriggerKindEnum.Event, TargetKind = TriggerTargetKindEnum.Employee, EmployeeId = Ids["employee"], Enabled = false, CreatedByUserId = _User }).ConfigureAwait(false);
            Ids["trigger"] = trigger.Id;
            Ids["fire"] = (await db.TriggerFires.CreateAsync(new TriggerFire { TenantId = _Tenant, TriggerId = trigger.Id, Kind = TriggerKindEnum.Event, Summary = Marker, Payload = Marker }).ConfigureAwait(false)).Id;
            // Switched off, so nothing connects to a chat service.
            ChatConnection chat = await db.ChatConnections.CreateAsync(new ChatConnection { TenantId = _Tenant, Name = Marker, Provider = ChatProviderEnum.Teams, Delivery = ChatDeliveryEnum.Https, Enabled = false, CreatedByUserId = _User }).ConfigureAwait(false);
            Ids["chatconnection"] = chat.Id;
            Ids["chatlink"] = (await db.ChatLinks.CreateAsync(new ChatLink { TenantId = _Tenant, ConnectionId = chat.Id, ChannelId = "org-channel-" + _Suffix, ChannelName = Marker, EmployeeId = Ids["employee"], Enabled = false, CreatedByUserId = _User }).ConfigureAwait(false)).Id;
            Ids["chatperson"] = (await db.ChatPeople.CreateAsync(new ChatPerson { TenantId = _Tenant, ConnectionId = chat.Id, AccountId = "org-account-" + _Suffix, AccountName = Marker, UserId = _User }).ConfigureAwait(false)).Id;
            Ids["standingapproval"] = (await db.StandingApprovals.CreateAsync(new StandingApproval { TenantId = _Tenant, EmployeeId = Ids["employee"], Acts = new List<HostCommandActKindEnum> { HostCommandActKindEnum.StoreCommand }, Reason = Marker, GrantedByUserId = _User }).ConfigureAwait(false)).Id;
            Ids["push"] = (await db.PushDevices.CreateAsync(new PushDevice { TenantId = _Tenant, UserId = _User, ExpoPushToken = "ExponentPushToken[" + _Suffix + "]", DeviceName = Marker }).ConfigureAwait(false)).Id;

            EmployeeService employees = new EmployeeService(db, new OrganizationTreeService(db));
            Employee remote = (await employees.CreateAsync(AuthContext.Authenticated(_Tenant, _User, false, true, "Test"), new Employee("org-remote-" + _Suffix, "employee.worker") { Description = Marker }, null, null, CancellationToken.None, EmployeeRuntimeKindEnum.Remote).ConfigureAwait(false)).Employee!;
            await db.RemoteAgents.CreateAsync(new RemoteAgent { EmployeeId = remote.Id, TenantId = _Tenant, Endpoint = "https://example.invalid/" + Marker }).ConfigureAwait(false);
            Ids["remote"] = remote.Id;
        }

        private async Task ReleaseAsync(DatabaseDriver db)
        {
            Release release = await db.Releases.CreateAsync(new Release { TenantId = _Tenant, UserId = _User, VesselId = Ids["vessel"], Title = Marker, Summary = Marker }).ConfigureAwait(false);
            Ids["release"] = release.Id;
            Ids["registry"] = (await db.Registries.CreateAsync(new PackageRegistry { TenantId = _Tenant, Name = "org-registry-" + _Suffix, Url = "https://example.invalid/" + Marker }).ConfigureAwait(false)).Id;
            await db.ReleaseRuns.CreateAsync(new ReleaseRun { TenantId = _Tenant, UserId = _User, ReleaseId = release.Id, VesselId = Ids["vessel"], State = ReleaseRunStateEnum.Failed, Message = Marker }).ConfigureAwait(false);
            Ids["approval"] = (await db.ReleaseApprovals.CreateAsync(new ReleaseApproval { TenantId = _Tenant, ReleaseId = release.Id, VesselId = Ids["vessel"], ProposedVersion = "1.0.0", Reason = Marker }).ConfigureAwait(false)).Id;
            PublishIntent intent = new PublishIntent { TenantId = _Tenant, RegistryId = Ids["registry"], VesselId = Ids["vessel"], Package = Marker, Version = "1.0.0", ClaimKey = "org/" + _Suffix, ReleaseId = release.Id, Reason = Marker };
            await db.PublishIntents.TryClaimAsync(intent).ConfigureAwait(false);
            Ids["intent"] = intent.Id;
            Ids["post"] = (await db.OutwardPosts.CreateAsync(new OutwardPost { TenantId = _Tenant, UserId = _User, VesselId = Ids["vessel"], ReleaseId = release.Id, Channel = "github:org/org/issues", Target = "1", Text = Marker }).ConfigureAwait(false)).Id;
            Propagation propagation = new Propagation { TenantId = _Tenant, UserId = _User, ReleaseId = release.Id, SourceVesselId = Ids["vessel"], SourceVesselName = Marker, CauseLineageId = Ids["lineage"], RootLineageId = Ids["lineage"] };
            await db.Propagations.TryCreateAsync(propagation).ConfigureAwait(false);
            Ids["propagation"] = propagation.Id;
        }

        #endregion
    }
}

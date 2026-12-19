namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Health;
    using Armada.Core.Services.Hiring;
    using Armada.Core.Services.Insights;
    using Armada.Core.Services.Peers;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Services.Releases;
    using Armada.Core.Services.Routing;
    using Armada.Core.Services.Scaffolding;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Services.Triggers;
    using Armada.Core.Settings;
    using Armada.Server.A2A;
    using Armada.Server.WebSocket;
    using SyslogLogging;

    /// <summary>
    /// Records every instrument through the method the product records it with: once with values as they come, and once with
    /// text and numbers that no enum has. Add a line here when an instrument arrives.
    /// </summary>
    internal static class InstrumentExercises
    {
        /// <summary>Text that must never reach a label.</summary>
        internal const string Hostile = "sk-live-91 /Users/ada/plan.md msn_4711";

        /// <summary>Record everything.</summary>
        internal static async Task RunAsync(TestDatabase db)
        {
            DateTime now = DateTime.UtcNow;
            DateTime before = now.AddMinutes(-3);
            await WaitsAsync(db).ConfigureAwait(false);
            Gauges(now);
            await db.Driver.VaultSecrets.CreateAsync(new Secret { TenantId = Constants.DefaultTenantId, Name = Hostile, Provider = SecretProviderEnum.Stored, ExpiresUtc = now.AddDays(5) }, null).ConfigureAwait(false);
            await VaultTelemetry.PublishExpiryAsync(db.Driver, now, CancellationToken.None).ConfigureAwait(false);
            SecretReference reference = new SecretReference();
            await VaultTelemetry.TrackAsync("resolve", reference, () => Task.FromResult(SecretResolution.Present(reference))).ConfigureAwait(false);
            await VaultTelemetry.TrackAsync(Hostile, reference, () => Task.FromResult(SecretResolution.Present(reference))).ConfigureAwait(false);
            await new ControlTelemetry(db.Driver).RefreshAsync(now.AddHours(1)).ConfigureAwait(false);

            foreach (int odd in new[] { 0, 999 })
            {
                string text = odd == 0 ? "person" : Hostile;
                TurnTelemetry.Started(new Turn { CreatedUtc = before });
                TurnTelemetry.Ended(new Turn { CreatedUtc = before, StartedUtc = before }, odd == 0 ? TurnStateEnum.Finished : (TurnStateEnum)odd, now);
                DecisionTelemetry.Decided((AuthorityOutcomeEnum)odd, (ToolActionClassEnum)odd, (AuthorityCallerEnum)odd);
                DecisionTelemetry.TakenOn((ToolActionClassEnum)odd, before, now);
                DecisionTelemetry.Answered(new AttentionEvent { Class = AttentionClassEnum.Answer, ItemKind = AttentionItemKindEnum.Proposal, Act = AttentionActEnum.Approved, CountsAsAttention = true, WaitedMs = 5, ItemId = Hostile });
                DecisionTelemetry.Answered(new AttentionEvent { Class = AttentionClassEnum.Answer, ItemKind = (AttentionItemKindEnum)odd, Act = (AttentionActEnum)odd, CountsAsAttention = true, WaitedMs = 5, ItemId = Hostile });
                DecisionTelemetry.ProposalStale(before, now);
                DecisionTelemetry.CredentialReveal((CredentialKindEnum)odd, (RevealOutcomeEnum)odd);
                DecisionTelemetry.Elevation((CredentialClientEnum)odd, odd == 0);
                LineageTelemetry.Tripped(new GuardEvent { Guard = (GuardEnum)odd, Action = (GuardActionEnum)odd });
                LineageTelemetry.Placed(new Freeze { Scope = (FreezeScopeEnum)odd, PlacedBy = (FreezePlacerEnum)odd });
                LineageTelemetry.Released(new Freeze { PlacedBy = FreezePlacerEnum.Guard, CreatedUtc = before, ReleasedUtc = now });
                LineageTelemetry.Closed(new Lineage { RootKind = (LineageRootKindEnum)odd, CreatedUtc = before, LastActivityUtc = now }, odd == 0);
                FindingTelemetry.Raised(new Finding { SubjectKind = (FindingSubjectKindEnum)odd });
                FindingTelemetry.Answered(new Finding { Disposition = (FindingDispositionEnum)odd, CreatedUtc = before, DisposedUtc = now }, true);
                FindingTelemetry.Checked(new Finding { Disposition = (FindingDispositionEnum)odd, Verification = (FindingVerificationEnum)odd });
                FindingTelemetry.Passed(odd);
                InsightsTelemetry.Rolled(odd == 0 ? "lineage_summaries" : Hostile, TimeSpan.FromSeconds(1));
                InsightsTelemetry.Behind(odd == 0 ? "lineage_summaries" : Hostile, odd);
                MessageTelemetry.Count(odd == 0, (InboxUrgencyEnum)odd, odd == 0 ? MessageTelemetry.Delivered : Hostile, TimeSpan.FromSeconds(1));
                InboxTelemetry.Depth(odd);
                InboxTelemetry.Redelivered();
                InboxTelemetry.Message((InboxItemKindEnum)odd, (InboxUrgencyEnum)odd, odd == 0 ? InboxTelemetry.Delivered : Hostile, TimeSpan.FromSeconds(1));
                PlanFitTelemetry.Checked((SliceFitResultEnum)odd, odd == 0, odd == 0 ? "plan" : Hostile, 2);
                PlanFitTelemetry.EnvelopeSet(odd == 0 ? "accepted" : Hostile);
                ToolServerTelemetry.RecordCall(odd == 0 ? ToolServerTelemetry.ArmadaSource : Hostile, odd == 0);
                ToolServerTelemetry.RecordProbe((ToolServerHealthEnum)odd);
                RuntimeLoginTelemetry.Verification((AgentRuntimeEnum)odd, odd == 0 ? "SignedIn" : Hostile);
                RuntimeLoginTelemetry.Cooldown((AgentRuntimeEnum)odd);
                RetuneTelemetry.Retuned((EmployeeRevisionOriginEnum)odd, (RetuneClassEnum)odd, odd == 0 ? "activated" : Hostile);
                RetuneTelemetry.TrialEnded((RetuneTrialKindEnum)odd, (RetuneTrialOutcomeEnum)odd);
                FanOutTelemetry.Closed((JoinPolicyEnum)odd, odd == 0 ? FanOutStateEnum.Met : (FanOutStateEnum)odd);
                UsageTelemetry.Schedule(odd == 0 ? "NotDue" : Hostile);
                UsageTelemetry.Start(odd == 0 ? "capture" : Hostile, odd == 0 ? "Codex" : Hostile).Dispose();
                UsageTelemetry.Deleted(odd == 0 ? "raw" : Hostile, 1);
                UsageTelemetry.ObservationAge(before);
                SessionTelemetry.Turn(odd == 0 ? SessionTelemetry.OutcomeFresh : Hostile, (AgentRuntimeEnum)odd, 12);
                CaptainSelectionTelemetry.Decision((UsageSelectionModeEnum)odd, text, text, (CaptainTargetKindEnum)odd, (CaptainSelectionStrategyEnum)odd);
                CaptainSelectionTelemetry.Wait((UsageSelectionModeEnum)odd, text);
                CaptainSelectionTelemetry.ObserveDivergence((CaptainSelectionStrategyEnum)odd);
                CaptainSelectionTelemetry.PersistenceFailure(text);
                CaptainSelectionTelemetry.Reconciled(text);
                CaptainSelectionTelemetry.Cooldown(text);
                CaptainSelectionTelemetry.RetentionDeleted(1);
                CaptainSelectionTelemetry.RecordStage(odd == 0 ? "evidence" : Hostile, text, 1);
                MemoryTelemetry.Written((MemoryScopeEnum)odd, odd == 0 ? MemoryTelemetry.OriginRun : Hostile);
                MemoryTelemetry.Injected((MemoryScopeEnum)odd, odd == 0 ? MemoryTelemetry.OriginTurn : Hostile, 40);
                EscalationTelemetry.Count(odd == 0, (EscalationLevelEnum)odd, (EscalationStepEnum)odd);
                EscalationTelemetry.Answered(odd == 0, (EscalationLevelEnum)odd, TimeSpan.FromMinutes(1));
                EscalationTelemetry.CountDispute(odd == 0 ? "opened" : Hostile);
                ChatTelemetry.Received((ChatProviderEnum)odd, new ChatEvent { State = odd == 0 ? ChatEventStateEnum.Handled : (ChatEventStateEnum)odd, Text = Hostile, AccountName = Hostile, HandledUtc = now });
                ChatTelemetry.Posted((ChatProviderEnum)odd, new ChatPost { State = odd == 0 ? ChatPostStateEnum.Undelivered : (ChatPostStateEnum)odd, ErrorCode = Hostile, Error = Hostile, Text = Hostile }, now);
                ChatTelemetry.Failed((ChatProviderEnum)odd, odd == 0 ? ChatTelemetry.CallPart : Hostile, odd == 0 ? "http_401" : Hostile);
                ChatTelemetry.Woke((ChatProviderEnum)odd);
                AgentTaskTelemetry.Count(odd == 0 ? AgentTaskTelemetry.Accepted : Hostile);
                ConsultTelemetry.Count(odd == 0 ? ConsultTelemetry.Answered : Hostile, TimeSpan.FromSeconds(1));
                WakeTelemetry.Ended(new Wake { Source = (WakeSourceEnum)odd, IntervalMinutes = 5 });
                WakeTelemetry.Started(new Wake { Source = (WakeSourceEnum)odd, DueUtc = before, StartedUtc = now });
                DirectoryTelemetry.Lookup(odd == 0, odd);
                NotificationTelemetry.Attempted(odd == 0 ? NotificationEventCatalog.Test : Hostile, (NotificationDeliveryStateEnum)odd);
                HiringTelemetry.Hired(odd == 0, (HireOutcomeEnum)odd);
                ScaffoldTelemetry.Count((VesselScaffoldOutcomeEnum)odd);
                TriggerTelemetry.Count((TriggerKindEnum)odd, (TriggerFireOutcomeEnum)odd);
                RoutingTelemetry.Chosen(new StageOutcome { Duty = DutyEnum.Build, CaptainTier = (CaptainTierEnum)odd, SizeBand = (SizeBandEnum)odd }, new Mission(Hostile));
                PeerTelemetry.PeerTask(odd == 0 ? PeerTelemetry.Admitted : Hostile);
                PeerTelemetry.AuthFailure();
                PeerTelemetry.RemoteTask(odd == 0 ? "A2A" : Hostile, odd == 0 ? "Completed" : Hostile, 1);
                PeerTelemetry.CardFetch(odd == 0 ? "changed" : Hostile);
                PeerTelemetry.Request(odd == 0 ? PeerTelemetry.Inbound : Hostile, odd == 0 ? "JSONRPC" : Hostile, odd == 0 ? "SendMessage" : Hostile, odd == 0 ? "ok" : Hostile, 1);
                PeerTelemetry.Task(PeerTelemetry.Outbound, odd == 0 ? "completed" : Hostile);
                A2ATelemetry.Push(odd == 0 ? "succeeded" : Hostile);
                Publishing(odd, before);
                SecretDeliveryTelemetry.RecordDelivery((SecretDeliveryModeEnum)odd, (SecretRunKindEnum)odd);
                SecretDeliveryTelemetry.RecordWithheld((SecretWithheldEnum)odd, (SecretRunKindEnum)odd);
                SecretDeliveryTelemetry.RecordGrant(odd == 0 ? "granted" : Hostile);
                SecretDeliveryTelemetry.RecordRedaction((RedactionStreamEnum)odd);
                BlackBoxMetrics.RecordEntry((BlackBoxPhaseEnum)odd, (BlackBoxStepEnum)odd, (MissionFailureKindEnum)odd, (BlackBoxTriageEnum)odd);
                BlackBoxMetrics.RecordCaptureFailure();
                BlackBoxMetrics.RecordGc(new BlackBoxGcReport { Expired = 1, Evicted = 1 });
                VesselHealthTelemetry.RecordEvaluation(odd == 0 ? "Succeeded" : Hostile);
                VesselHealthTelemetry.RecordCriterionDuration(odd == 0 ? "Dependencies" : Hostile, 1);
                foreach (StageDispositionEnum disposition in new[] { StageDispositionEnum.TieredUp, StageDispositionEnum.OutputRepair, (StageDispositionEnum)odd })
                    StageOutcomeMetrics.Record(new StageOutcome { Duty = (DutyEnum)odd, Runtime = (AgentRuntimeEnum)odd, Model = Hostile, Disposition = disposition, FailureKind = (MissionFailureKindEnum)odd, RuntimeFailureKind = (RuntimeFailureKindEnum)odd, ContractRepairKind = (ContractRepairKindEnum)odd, DurationMs = 5 });
                new WebSocketCommandMeasurement().Record((WebSocketCommandOutcomeEnum)odd);
            }
        }

        private static void Gauges(DateTime now)
        {
            OrganizationTelemetry.Publish(new EmployeeCensus { Depth = 2, Groups = new List<EmployeeCensusGroup> { new EmployeeCensusGroup { Employees = 3 } }, Spans = new List<ManagerSpan> { new ManagerSpan { DirectReports = 2, Managers = 1 } } });
            RuntimeLoginTelemetry.Publish(new[] { new RuntimeLogin { Name = Hostile } });
            CaptainSelectionTelemetry.Reservations(new Dictionary<UsageReservationStateEnum, long> { { UsageReservationStateEnum.Active, 1 } });
            EscalationTelemetry.SetOpen(1);
            BlackBoxMetrics.SetBytes(new[] { new BlackBoxStorageTargetUsage { Bytes = 5 } });
            Dictionary<string, int> runtimes = new Dictionary<string, int> { { "Codex", 1 } };
            ConcurrencyGaugeState.Publish(new ConcurrencyGaugeSnapshot { ActiveByRuntime = runtimes, SlotsInUseByRuntime = runtimes, SlotsTotalByRuntime = runtimes, VoyageSlotsInUse = 1, VoyageSlotsTotal = 2, UnlimitedVessels = 1 });
            UsageTelemetry.ObservationAge(now);
        }

        private static void Publishing(int odd, DateTime before)
        {
            RegistryKindEnum registry = (RegistryKindEnum)odd;
            PublishTelemetry.Ended((ReleaseRunStateEnum)odd, odd == 0);
            PublishTelemetry.Entered((ReleaseStageEnum)odd);
            PublishTelemetry.Reached(registry, (PublishIntentStateEnum)odd);
            PublishTelemetry.Settled((PublishSettlementEnum)odd);
            PublishTelemetry.Probed(registry, (RegistryVersionStateEnum)odd);
            PublishTelemetry.Blocked((ReleaseConditionEnum)odd);
            PublishTelemetry.Approval((ReleaseApprovalKindEnum)odd, (ReleaseApprovalStateEnum)odd);
            PublishTelemetry.KeySuspect(registry);
            PublishTelemetry.Confirmed(registry, 3);
            PublishTelemetry.Attempted(registry, (PublishAttemptOutcomeEnum)odd, 3);
            PublishingTelemetry.RecordPropagation(new Propagation { Targets = new List<PropagationTarget> { new PropagationTarget { State = (PropagationTargetStateEnum)odd } } });
            PublishingTelemetry.RecordUpdate((PropagationTargetStateEnum)odd);
            PublishingTelemetry.RecordPost(new OutwardPost { Kind = (OutwardPostKindEnum)odd, State = (OutwardPostStateEnum)odd });
            PublishingTelemetry.RecordWorkflow(new ReleaseWorkflow { State = (ReleaseWorkflowStateEnum)odd });
        }

        // A mission that waited on a gate for longer than the warning, changed gates and was assigned.
        private static async Task WaitsAsync(TestDatabase db)
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.Concurrency.StarvationWarningMinutes = 1;
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            MissionWaitTracker tracker = new MissionWaitTracker(db.Driver, settings, logging);
            Mission mission = await db.Driver.Missions.CreateAsync(new Mission(Hostile) { CreatedUtc = DateTime.UtcNow.AddHours(-1) }).ConfigureAwait(false);
            await tracker.ObserveWaitAsync(mission, MissionWaitGateEnum.GlobalSlot, null, CancellationToken.None).ConfigureAwait(false);
            await tracker.ObserveWaitAsync(mission, MissionWaitGateEnum.CaptainSlot, null, CancellationToken.None).ConfigureAwait(false);
        }
    }
}

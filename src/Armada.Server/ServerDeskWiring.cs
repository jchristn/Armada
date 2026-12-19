namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Ask;

    /// <summary>
    /// Composes inboxes (AG-5.3), desks (AG-5.4), reports and briefs (AG-5.10), notification endpoints (AG-5.11) and delivery
    /// preferences (AG-5.12) into the Admiral: the services, what marks desks stale, the sources of notification events, and
    /// the loops that redeliver inbox items, send deliveries and watch conditions.
    /// </summary>
    internal static class ServerDeskWiring
    {
        /// <summary>
        /// Time between two sweeps of inbox redeliveries and expiries.
        /// </summary>
        internal static readonly TimeSpan InboxSweepInterval = TimeSpan.FromSeconds(15);

        /// <summary>
        /// Time between two passes of the notification sender.
        /// </summary>
        internal static readonly TimeSpan SendInterval = TimeSpan.FromSeconds(5);

        /// <summary>
        /// Time between two looks at the conditions that raise notification events.
        /// </summary>
        internal static readonly TimeSpan MonitorInterval = TimeSpan.FromSeconds(60);

        /// <summary>
        /// Type of the event sent when a report is filed.
        /// </summary>
        internal const string ReportFiledEventType = "report.filed";

        private const string _Header = "[ServerDeskWiring] ";
        private const long StaleDebounceMilliseconds = 2000;
        private static long _LastStaleTick = Int64.MinValue / 2;

        /// <summary>
        /// Create the services and connect them. Call after the conversation turns, the vault and the agent tasks, and before
        /// the routes and tools.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <exception cref="ArgumentNullException">Thrown when components is null.</exception>
        internal static void Apply(ArmadaServerComponents components)
        {
            ArgumentNullException.ThrowIfNull(components);
            DeskService desks = new DeskService(components.Database, components.Logging, components.Time) { Wakes = new DeskWakeReader(components.Database) };
            components.Desks = desks;
            components.AskTurns.Desks = desks;

            NotificationDispatcher notifications = new NotificationDispatcher(components.Database, components.Settings, components.Logging, components.Time)
            {
                Sender = new NotificationSender(components.SecretStore, components.OutboundPolicy, components.Settings, components.Time)
            };
            components.Notifications = notifications;
            components.NotificationEndpoints = new NotificationEndpointService(components.Database, components.SecretStore, components.OutboundPolicy, components.Time);
            components.NotificationMonitor = new NotificationMonitor(components.Database, components.Settings, notifications, components.Logging, components.Time);
            SemaphoreSlim sendNow = new SemaphoreSlim(0, 1);
            notifications.OnQueued = () =>
            {
                if (sendNow.CurrentCount == 0) try { sendNow.Release(); } catch (SemaphoreFullException) { }
            };

            EmployeeInboxService inbox = new EmployeeInboxService(components.Database, components.Logging)
            {
                Turns = new ManagementTurns(components.Database, components.AskTurns),
                StartTurn = (conversationId, token) => components.AskTurns.StartNextAsync(conversationId, token),
                Freezes = components.FreezeGate,
                Notifications = notifications
            };
            inbox.OnChanged = item => Stale(components, item.TenantId);
            components.EmployeeInbox = inbox;
            components.PlanFit.Inbox = inbox;
            components.AskTurns.Queue.Returns = inbox;

            ReportService reports = new ReportService(components.Database, components.Logging, components.Time) { Notifications = notifications, Settings = components.Settings };
            reports.OnFiled = report => Filed(components, report);
            components.Reports = reports;
            components.Artifacts.Reports = reports;

            DeliveryPreferenceService preferences = new DeliveryPreferenceService(components.Database);
            components.DeliveryPreferences = preferences;
            if (components.PushNotifications != null) components.PushNotifications.Preferences = preferences;
            Action<AttentionEvent>? answered = components.AttentionCommitted;
            components.AttentionCommitted = attention =>
            {
                answered?.Invoke(attention);
                if (components.PushNotifications != null) Run(components, () => components.PushNotifications.WithdrawAsync(attention.ItemId), "withdrawing the push of " + attention.ItemId);
            };

            components.Retention.Rules.Add(new NotificationDeliveryRetention(components.Database));
            components.Retention.Rules.Add(new ReportRetention(components.Database));
            Hook(components, notifications);
            HookChanges(components, notifications);
            Loops(components, inbox, notifications, sendNow);
        }

        private static void Hook(ArmadaServerComponents components, NotificationDispatcher notifications)
        {
            Action<Proposal>? created = components.Conversations.OnProposalCreated;
            components.Conversations.OnProposalCreated = proposal =>
            {
                created?.Invoke(proposal);
                Stale(components, proposal.TenantId);
                Raise(components, notifications, proposal.TenantId, NotificationEventCatalog.ProposalWaiting, "proposal", proposal.Id,
                    "A proposal waits for an answer: " + (String.IsNullOrWhiteSpace(proposal.SummaryText) ? proposal.ToolName : proposal.SummaryText), "/inbox?kind=proposal");
            };

            Action<Mission, Incident>? exhausted = components.MissionRecovery.OnRecoveryExhausted;
            components.MissionRecovery.OnRecoveryExhausted = (original, incident) =>
            {
                exhausted?.Invoke(original, incident);
                Raise(components, notifications, original.TenantId, NotificationEventCatalog.RecoveryExhausted, "mission", original.Id,
                    "Recovery of mission " + original.Title + " was exhausted; incident " + incident.Id + " is open", "/incidents/" + incident.Id);
            };

            Func<Turn, bool, string?, Task>? ended = components.AskTurns.OnTurnEnded;
            components.AskTurns.OnTurnEnded = async (turn, finished, text) =>
            {
                if (ended != null) await ended(turn, finished, text).ConfigureAwait(false);
                Stale(components, turn.TenantId);
                if (!finished && turn.State == TurnStateEnum.Failed && !String.IsNullOrEmpty(turn.EmployeeId))
                    Raise(components, notifications, turn.TenantId, NotificationEventCatalog.RunFailed, "turn", turn.Id,
                        "A run of employee " + turn.EmployeeId + " failed", "/employees/" + turn.EmployeeId + "?tab=activity");
            };

            if (components.WebSocketHub != null)
            {
                components.WebSocketHub.EntityChanged += (entityType, entityId) =>
                {
                    // Changes come in bursts; one write marks every desk stale, at most every two seconds.
                    long now = Environment.TickCount64;
                    long last = Interlocked.Read(ref _LastStaleTick);
                    if (now - last >= StaleDebounceMilliseconds && Interlocked.CompareExchange(ref _LastStaleTick, now, last) == last) Stale(components, null);
                    if (entityType == "mission") Run(components, () => components.NotificationMonitor.OnMissionChangedAsync(entityId), "the notification of mission " + entityId);
                };
            }
        }

        // Hires, retunes, trials and releases, told where each happens.
        private static void HookChanges(ArmadaServerComponents components, NotificationDispatcher notifications)
        {
            Action<ArmadaEvent>? hired = components.Hiring.OnHired;
            components.Hiring.OnHired = evt =>
            {
                hired?.Invoke(evt);
                Raise(components, notifications, NotificationOccurrences.Hired(evt));
            };

            Action<OrganizationChangeEvent>? retuned = components.Retunes.OnRetuned;
            components.Retunes.OnRetuned = change =>
            {
                retuned?.Invoke(change);
                RaiseChange(components, notifications, change);
            };

            Action<OrganizationChangeEvent>? tried = components.Trials.OnTrialChanged;
            components.Trials.OnTrialChanged = change =>
            {
                tried?.Invoke(change);
                RaiseChange(components, notifications, change);
            };

            Action<Release>? published = components.ReleaseService.OnPublished;
            components.ReleaseService.OnPublished = release =>
            {
                published?.Invoke(release);
                Raise(components, notifications, NotificationOccurrences.Published(release));
            };
        }

        private static void RaiseChange(ArmadaServerComponents components, NotificationDispatcher notifications, OrganizationChangeEvent change)
        {
            Run(components, async () =>
            {
                Employee? employee = await components.Database.Employees.ReadAsync(change.EmployeeId).ConfigureAwait(false);
                NotificationOccurrence? occurrence = NotificationOccurrences.Organization(change, employee?.Name);
                if (occurrence != null) await notifications.RaiseAsync(occurrence).ConfigureAwait(false);
            }, "the notification of a change to " + change.EmployeeId);
        }

        private static void Raise(ArmadaServerComponents components, NotificationDispatcher notifications, NotificationOccurrence? occurrence)
        {
            if (occurrence != null) Run(components, () => notifications.RaiseAsync(occurrence), "raising " + occurrence.EventName + " for " + occurrence.SubjectId);
        }

        private static void Loops(ArmadaServerComponents components, EmployeeInboxService inbox, NotificationDispatcher notifications, SemaphoreSlim sendNow)
        {
            CancellationToken stop = components.TokenSource.Token;
            Loop(components, stop, InboxSweepInterval, () => inbox.SweepAsync(stop), "inbox sweep", null);
            Loop(components, stop, SendInterval, () => notifications.SendDueAsync(stop), "notification send", sendNow);
            Loop(components, stop, MonitorInterval, () => components.NotificationMonitor.SweepAsync(stop), "notification monitor", null);
        }

        private static void Loop(ArmadaServerComponents components, CancellationToken stop, TimeSpan interval, Func<Task> work, string what, SemaphoreSlim? wake)
        {
            _ = Task.Run(async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    try
                    {
                        await work().ConfigureAwait(false);
                        if (wake != null) await wake.WaitAsync(interval, stop).ConfigureAwait(false);
                        else await Task.Delay(interval, stop).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (stop.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        components.Logging.Warn(_Header + what + " failed: " + ex.Message);
                        try { await Task.Delay(interval, stop).ConfigureAwait(false); } catch (OperationCanceledException) { break; }
                    }
                }
            });
        }

        private static void Filed(ArmadaServerComponents components, Report report)
        {
            Stale(components, report.TenantId);
            components.WebSocketHub?.BroadcastToTenant(report.TenantId, ReportFiledEventType, new
            {
                id = report.Id, employeeId = report.EmployeeId, kind = report.Kind.ToString(), health = report.Health.ToString(), audience = report.Audience.ToString()
            });
            if (report.Kind != ReportKindEnum.Brief || components.PushNotifications == null) return;
            Run(components, async () =>
            {
                Employee? root = await components.Database.Employees.ReadAsync(report.EmployeeId).ConfigureAwait(false);
                if (root?.OwnerUserId != null) components.PushNotifications.Enqueue(Armada.Core.Services.Push.PushNotificationService.FromBrief(report, root.OwnerUserId));
            }, "the push of brief " + report.Id);
        }

        internal static void Stale(ArmadaServerComponents components, string? tenantId)
        {
            Run(components, () => components.Desks.MarkStaleAsync(tenantId), "marking desks stale");
        }

        private static void Raise(ArmadaServerComponents components, NotificationDispatcher notifications, string? tenantId, string eventName, string subjectType, string subjectId, string title, string link)
        {
            if (String.IsNullOrEmpty(tenantId)) return;
            Run(components, () => notifications.RaiseAsync(new NotificationOccurrence
            {
                TenantId = tenantId,
                EventName = eventName,
                SubjectType = subjectType,
                SubjectId = subjectId,
                Title = title.Length > 300 ? title.Substring(0, 300) : title,
                Link = link,
                DedupeKey = eventName + ":" + subjectId
            }), "raising " + eventName + " for " + subjectId);
        }

        private static void Run(ArmadaServerComponents components, Func<Task> work, string what)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await work().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    components.Logging.Warn(_Header + what + " failed: " + ex.Message);
                }
            });
        }
    }
}

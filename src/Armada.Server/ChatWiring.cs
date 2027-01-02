namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Chat.Teams;
    using Armada.Core.Services.Triggers;

    /// <summary>
    /// Composes Slack and Microsoft Teams (AG-16) into the Admiral: the services, the loop that holds the connections, the
    /// retention of their records, and the chat.changed event.
    /// </summary>
    internal static class ChatWiring
    {
        /// <summary>
        /// Time between two passes over the connections. Well within the lease.
        /// </summary>
        internal static readonly TimeSpan PassInterval = TimeSpan.FromSeconds(5);

        private const string _Header = "[ChatWiring] ";
        private const int _CatchUpEvery = 12;
        private static readonly TimeSpan _CatchUpOver = TimeSpan.FromHours(4);

        /// <summary>
        /// Create the chat services and start their loop. Call before the routes.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <param name="guard">Limits the posts.</param>
        /// <param name="connectors">Makes the connectors, or null for the real services.</param>
        /// <exception cref="ArgumentNullException">Thrown when the components or the guard are null.</exception>
        internal static void Apply(ArmadaServerComponents components, LoopGuard guard, IChatConnectorFactory? connectors = null)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(guard);
            ChatConnectionService connections = new ChatConnectionService(components.Database, components.SecretStore);
            ChatLinkService links = new ChatLinkService(components.Database);
            ChatPeopleService people = new ChatPeopleService(components.Database, components.Time);
            ChatOutbox outbox = new ChatOutbox(components.Database, components.Time, components.Logging) { Freezes = components.FreezeGate, Guard = guard, Redactor = components.SecretText };
            ChatIntake intake = new ChatIntake(components.Database, people, outbox, components.Time, components.Logging) { Freezes = components.FreezeGate, Names = new ChatNames(components.Database, people, components.Time, components.Logging) };
            ChatConnectorFactory services = new ChatConnectorFactory(components.OutboundPolicy, components.Logging);
            ChatHost host = new ChatHost(components.Database, connections, connectors ?? services, intake, outbox, components.Time, components.Logging);
            intake.Triggers = new ChatTriggers(components.Database, components.TriggerReceiver);
            links.FindChannel = host.LookUpAsync;
            intake.OnStored = host.Wake;
            outbox.OnQueued = host.Wake;
            CancellationToken stop = components.TokenSource.Token;
            connections.OnChanged = connection =>
            {
                Broadcast(components, connection.TenantId, "Connection", connection.Id, connection.Id, connection.State.ToString());
                _ = Task.Run(() => PassAsync(components, host, null, stop));
            };
            links.OnChanged = link => Broadcast(components, link.TenantId, "Link", link.Id, link.ConnectionId, null);
            people.OnChanged = person => Broadcast(components, person.TenantId, "Person", person.Id, person.ConnectionId, null);
            host.OnState = connection => Broadcast(components, connection.TenantId, "Connection", connection.Id, connection.Id, connection.State.ToString());
            outbox.OnChanged = post =>
            {
                Broadcast(components, post.TenantId, "Post", post.Id, post.ConnectionId, post.State.ToString());
            };
            components.Chat = new ChatComponents
            {
                Connections = connections, Links = links, People = people, Outbox = outbox, Posts = new ChatPostService(components.Database, links, outbox), Intake = intake, Host = host, Services = services,
                Teams = services.Inbound(components.Database, intake, components.Time)
            };
            components.Chat.Voice = new ChatVoice(components.Database, components.Authority, outbox) { Messages = components.AgentMessages };
            ChatFeed feed = new ChatFeed(components.Database, outbox, components.Time, components.Logging);
            ChatFeedHandler feedHandler = new ChatFeedHandler(components.Database, components.AgentMessages, intake);
            intake.Handlers[ChatLinkKindEnum.TeamFeed] = feedHandler;
            intake.Handlers[ChatLinkKindEnum.Lineage] = feedHandler;
            Follow(components, feed, stop);
            ChatCards cards = new ChatCards(components.Database, new InboxService(components.Database, components.Logging, components.Settings), new Ask.InboxAnswers(components.Database, components.AskActions, components.Logging),
                people, outbox, intake, () => components.Settings.A2A.PublicBaseUrl, components.Time, components.Logging);
            intake.Handlers[ChatLinkKindEnum.NeedsYou] = cards;
            ChatAnswers answers = new ChatAnswers(components.Database, outbox, components.Logging);
            intake.Questions = answers.Questions;
            components.Conversations.Questions.OnClosed += set => Tell(components, answers.Questions, set, stop);
            intake.Handlers[ChatLinkKindEnum.Office] = new ChatOfficeHandler(components.Database, components.Conversations, components.AskTurns, intake, answers);
            Func<Turn, bool, string?, Task>? ended = components.AskTurns.OnTurnEnded;
            components.AskTurns.OnTurnEnded = async (turn, finished, text) =>
            {
                try
                {
                    if (ended != null) await ended(turn, finished, text).ConfigureAwait(false);
                }
                finally
                {
                    await answers.OnTurnEndedAsync(turn, finished, text).ConfigureAwait(false);
                }
            };
            components.Retention.Rules.Add(new ChatRetention(components.Database));
            _ = Task.Run(async () =>
            {
                for (int pass = 0; !stop.IsCancellationRequested; pass++)
                {
                    if (pass % _CatchUpEvery == 1) await CatchUpAsync(components, answers, feed, stop).ConfigureAwait(false);
                    await PassAsync(components, host, cards, stop).ConfigureAwait(false);
                    await Task.Delay(PassInterval, stop).ConfigureAwait(false);
                }
            });
        }

        private static async Task PassAsync(ArmadaServerComponents components, ChatHost host, ChatCards? cards, CancellationToken stop)
        {
            try
            {
                await host.PassAsync(stop).ConfigureAwait(false);
                if (cards != null) await cards.PassAsync(stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                // The Admiral stops.
            }
            catch (Exception ex)
            {
                components.Logging.Warn(_Header + "chat pass failed: " + ex.Message);
            }
        }

        // What employees say to each other goes to the feeds after the events of the dashboard, one at a time: a thread reads
        // in the order in which the work happened.
        private static void Follow(ArmadaServerComponents components, ChatFeed feed, CancellationToken stop)
        {
            ChatFeedOrder order = new ChatFeedOrder((what, ex) => components.Logging.Warn(_Header + what + " was not shown in its feeds: " + ex.Message));
            components.AgentMessages.OnSent += change => order.Add("message " + change.Id, () => feed.OnMessageAsync(change, stop));
            components.Consults.OnChanged += change => order.Add("consult " + change.Id, () => feed.OnConsultAsync(change, stop));
            components.AgentTasks.OnChanged += change => order.Add("task " + change.Id, () => feed.OnTaskAsync(change, stop));
            if (components.Findings != null) components.Findings.OnChanged += change => order.Add("finding " + change.Id, () => feed.OnFindingAsync(change, stop));
            if (components.Findings != null) components.Findings.OnReviewPassed += change => order.Add("review " + change.Id, () => feed.OnReviewPassedAsync(change, stop));
            if (components.Escalations != null) components.Escalations.OnChanged += change => order.Add("escalation " + change.Id, () => feed.OnEscalationAsync(change, stop));
        }

        private static async Task CatchUpAsync(ArmadaServerComponents components, ChatAnswers answers, ChatFeed feed, CancellationToken stop)
        {
            try
            {
                await answers.CatchUpAsync(components.Time.GetUtcNow().UtcDateTime - _CatchUpOver, stop).ConfigureAwait(false);
                await feed.CatchUpAsync(stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                // The Admiral stops.
            }
            catch (Exception ex)
            {
                components.Logging.Warn(_Header + "answers were not caught up: " + ex.Message);
            }
        }

        // Whoever closes a set does not wait for the posts about it.
        private static void Tell(ArmadaServerComponents components, ChatQuestions questions, ConversationQuestionSet set, CancellationToken stop)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await questions.OnClosedAsync(set, stop).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested)
                {
                    // The Admiral stops.
                }
                catch (Exception ex)
                {
                    components.Logging.Warn(_Header + "the end of " + set.Id + " was not shown in its thread: " + ex.Message);
                }
            });
        }

        private static void Broadcast(ArmadaServerComponents components, string tenantId, string kind, string id, string connectionId, string? state)
        {
            components.WebSocketHub?.BroadcastToTenant(tenantId, "chat.changed", new { id = id, kind = kind, connectionId = connectionId, state = state });
        }
    }
}

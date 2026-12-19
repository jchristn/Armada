namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;
    using SyslogLogging;

    /// <summary>
    /// Messages between employees, and from people to employees (AG-7.5). A message goes to the inbox of each recipient, whose
    /// turn reads it as outside text. An employee's message is refused, in this order, when a freeze holds it, without a line
    /// to a recipient, at the hop limit, at the thread size and at the send rate. Thread safe.
    /// </summary>
    public sealed class AgentMessageService : IGuardThreads
    {
        #region Public-Members

        /// <summary>
        /// Longest body.
        /// </summary>
        public const int MaxBodyLength = 16000;

        /// <summary>
        /// Most recipients of one message.
        /// </summary>
        public const int MaxRecipients = 20;

        /// <summary>
        /// Most messages a thread detail lists.
        /// </summary>
        public const int MaxThreadMessages = 200;

        /// <summary>
        /// Code of a refusal because the thread is closed.
        /// </summary>
        public const string ThreadClosedCode = "ThreadClosed";

        /// <summary>
        /// Where messages are filed for the turns of employees. Null until the Admiral's turns start; a message sent before that
        /// is filed by <see cref="RecoverAsync"/>.
        /// </summary>
        public IManagementTurns? Turns { get; set; } = null;

        /// <summary>
        /// Wakes the recipients of urgent messages, or null.
        /// </summary>
        public IMessageWakes? Wakes { get; set; } = null;

        /// <summary>
        /// Called with every message that was sent, or null.
        /// </summary>
        public Action<AgentMessageChange>? OnSent { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[AgentMessageService] ";
        private readonly DatabaseDriver _Database;
        private readonly LineageContext _Lineages;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="lineages">Lineages, with the guards and the freeze gate.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AgentMessageService(DatabaseDriver database, LineageContext lineages, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Send a message from the calling employee or person.
        /// </summary>
        /// <param name="caller">The run of the sending employee, or a person.</param>
        /// <param name="request">The message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The message, with its thread and recipients.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">The request is not valid.</exception>
        /// <exception cref="KeyNotFoundException">No such employee or thread.</exception>
        /// <exception cref="FrozenException">A freeze holds the sender, its lineage or a recipient.</exception>
        /// <exception cref="OrganizationRefusedException">No line reaches a recipient, or the thread is closed.</exception>
        /// <exception cref="GuardTrippedException">The hop limit, the thread size or the send rate is reached.</exception>
        public async Task<AgentMessage> SendAsync(AuthContext caller, MessageSendRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            try
            {
                using (await _Lineages.Guard.Acts.AcquireAsync("send:" + caller.TenantId, token).ConfigureAwait(false))
                    return await SendCoreAsync(caller, request, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is FrozenException || ex is OrganizationRefusedException || ex is GuardTrippedException)
            {
                MessageTelemetry.Count(String.IsNullOrEmpty(caller.EmployeeId), request.Urgency, MessageTelemetry.Refused);
                AgentActScope.Refused(ex is FrozenException ? FrozenException.ErrorCode : ex is OrganizationRefusedException refused ? refused.Code : GuardTrippedException.ErrorCode);
                throw;
            }
        }

        /// <summary>
        /// A thread with its latest messages.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Thread id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The thread.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such thread, or the caller may not see it.</exception>
        public async Task<MessageThreadDetail> ReadThreadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            MessageThread? thread = String.IsNullOrWhiteSpace(id) ? null : await _Database.AgentMessages.ReadThreadAsync(id.Trim(), token).ConfigureAwait(false);
            List<AgentMessageRecipient> participants = thread == null ? new List<AgentMessageRecipient>() : await _Database.AgentMessages.EnumerateParticipantsAsync(thread.Id, token).ConfigureAwait(false);
            if (thread == null || !await CanSeeAsync(caller, thread, participants, token).ConfigureAwait(false)) throw new KeyNotFoundException("Message thread not found: " + id + ". List the threads to see their ids.");
            MessageThreadDetail detail = new MessageThreadDetail { Thread = thread, Messages = await _Database.AgentMessages.EnumerateLatestAsync(thread.Id, MaxThreadMessages, token).ConfigureAwait(false) };
            await NameAsync(detail.Messages, token).ConfigureAwait(false);
            foreach (AgentMessage message in detail.Messages) message.Subject = thread.Subject;
            return detail;
        }

        /// <summary>
        /// One page of the threads the caller may see: an administrator those of the tenant, anyone else those they take part in
        /// and those of work that answers to them.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public Task<EnumerationResult<MessageThread>> EnumerateThreadsAsync(AuthContext caller, EnumerationQuery query, MessageThreadCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.AgentMessages.EnumerateThreadsAsync(query, ScopedEnumerationFilter.ForScopedEntity(caller), criteria, token);
        }

        /// <summary>
        /// One page of the messages the caller may see, by the rule of <see cref="EnumerateThreadsAsync"/>.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public async Task<EnumerationResult<AgentMessage>> EnumerateAsync(AuthContext caller, EnumerationQuery query, AgentMessageCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            EnumerationResult<AgentMessage> page = await _Database.AgentMessages.EnumeratePageAsync(query, ScopedEnumerationFilter.ForScopedEntity(caller), criteria, token).ConfigureAwait(false);
            await NameAsync(page.Objects, token).ConfigureAwait(false);
            return page;
        }

        /// <summary>
        /// Mark what a turn read as delivered, when the turn ended.
        /// </summary>
        /// <param name="turn">The turn.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many messages it had taken up.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public async Task<int> OnTurnEndedAsync(Turn turn, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(turn);
            List<AgentMessage> delivered = await _Database.AgentMessages.MarkDeliveredAsync(turn.Id, token).ConfigureAwait(false);
            foreach (AgentMessage message in delivered)
            {
                DateTime? at = message.Recipients.FirstOrDefault()?.DeliveredUtc;
                MessageTelemetry.Count(message.SenderEmployeeId == null, message.Urgency, MessageTelemetry.Delivered, (at ?? DateTime.UtcNow) - message.CreatedUtc);
                await LineageTrace.EnsureAsync(_Database, message.LineageId, token).ConfigureAwait(false);
                LineageTrace.Record(LineageTrace.MessageSpan, new RunWork { LineageId = message.LineageId, EmployeeId = message.SenderEmployeeId, TurnId = turn.Id }, message.CreatedUtc, at ?? DateTime.UtcNow, MessageTelemetry.Delivered, "armada.message.id", message.Id);
            }

            return delivered.Count;
        }

        /// <summary>
        /// File the messages that were stored and never reached an inbox, because the Admiral stopped or its turns had not
        /// started. Call it once at the start.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many messages were filed.</returns>
        public async Task<int> RecoverAsync(CancellationToken token = default)
        {
            if (Turns == null) return 0;
            List<AgentMessage> unfiled = await _Database.AgentMessages.EnumerateUnfiledAsync(500, token).ConfigureAwait(false);
            await NameAsync(unfiled, token).ConfigureAwait(false);
            foreach (AgentMessage message in unfiled)
            {
                message.Subject = (await _Database.AgentMessages.ReadThreadAsync(message.MessageThreadId, token).ConfigureAwait(false))?.Subject;
                await DeliverAsync(message, token).ConfigureAwait(false);
            }

            return unfiled.Count;
        }

        /// <inheritdoc />
        public Task StopAsync(string threadId, GuardEvent trip, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trip);
            string reason = trip.Detail ?? trip.Guard.ToString();
            return trip.Action == GuardActionEnum.CloseThread ? _Database.AgentMessages.CloseThreadAsync(threadId, reason, token) : _Database.AgentMessages.FreezeThreadAsync(threadId, reason, token);
        }

        #endregion

        #region Private-Methods

        private async Task<AgentMessage> SendCoreAsync(AuthContext caller, MessageSendRequest request, CancellationToken token)
        {
            string body = (request.Body ?? String.Empty).Trim();
            if (body.Length == 0) throw new ArgumentException("body is required.");
            if (body.Length > MaxBodyLength) throw new ArgumentException("body is longer than " + MaxBodyLength + " characters.");
            if (!Enum.IsDefined(request.Urgency)) throw new ArgumentException("urgency must be Normal or Urgent.");
            string tenant = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
            ContactLines lines = await ContactLines.ReadAsync(_Database, tenant, token).ConfigureAwait(false);
            Employee? sender = String.IsNullOrEmpty(caller.EmployeeId) ? null : lines.ById(caller.EmployeeId) ?? throw new KeyNotFoundException("The employee of this run no longer exists.");

            MessageThread? thread = null;
            List<AgentMessageRecipient> participants = new List<AgentMessageRecipient>();
            if (!String.IsNullOrWhiteSpace(request.MessageThreadId))
            {
                thread = await _Database.AgentMessages.ReadThreadAsync(request.MessageThreadId.Trim(), token).ConfigureAwait(false);
                if (thread != null) participants = await _Database.AgentMessages.EnumerateParticipantsAsync(thread.Id, token).ConfigureAwait(false);
                // An employee answers only where it takes part; a person also where it may read.
                bool allowed = thread != null && thread.TenantId == tenant && (sender != null ? participants.Any(p => p.EmployeeId == sender.Id) : await CanSeeAsync(caller, thread, participants, token).ConfigureAwait(false));
                if (!allowed) throw new KeyNotFoundException("Message thread not found: " + request.MessageThreadId.Trim() + ". Leave messageThreadId out to start a new one.");
            }

            List<AgentMessageRecipient> recipients = new List<AgentMessageRecipient>();
            List<Employee> employees = new List<Employee>();
            List<string> to = (request.To ?? new List<string>()).Where(t => !String.IsNullOrWhiteSpace(t)).ToList();
            foreach (string reference in to)
            {
                Employee employee = lines.Find(caller, reference);
                if (employee.Id != sender?.Id && !employees.Any(e => e.Id == employee.Id)) employees.Add(employee);
            }

            if (to.Count == 0)
            {
                foreach (AgentMessageRecipient participant in participants)
                {
                    Employee? employee = lines.ById(participant.EmployeeId);
                    if (employee != null && employee.Id != sender?.Id && employee.Status == EmployeeStatusEnum.Active) employees.Add(employee);
                    else if (participant.UserId != null && (sender != null || participant.UserId != caller.UserId)) recipients.Add(new AgentMessageRecipient { UserId = participant.UserId, DeliveredUtc = DateTime.UtcNow });
                }
            }

            if (employees.Count + recipients.Count == 0) throw new ArgumentException(thread == null ? "to is required: one or more employees, by ID, name or handle." : "Nobody else takes part in this thread. Name a recipient in to.");
            if (employees.Count + recipients.Count > MaxRecipients) throw new ArgumentException("A message goes to at most " + MaxRecipients + " recipients.");

            LineagePosition? position = await _Lineages.PositionOfAsync(caller, token).ConfigureAwait(false);
            FreezeHold? hold = sender == null ? null : await _Lineages.Gate.FindHoldAsync(tenant, sender.Id, position?.LineageId, token).ConfigureAwait(false);
            foreach (Employee employee in employees) hold ??= await _Lineages.Gate.FindHoldAsync(tenant, employee.Id, null, token).ConfigureAwait(false);
            if (hold != null) throw new FrozenException(hold);
            if (sender != null)
            {
                foreach (Employee employee in employees)
                    await lines.RequireAsync(sender, employee, position?.LineageId, participants.Any(p => p.EmployeeId == employee.Id), token).ConfigureAwait(false);
            }

            foreach (Employee employee in employees.Where(e => e.Status != EmployeeStatusEnum.Active)) throw new ArgumentException(employee.Name + " is " + employee.Status + " and takes no messages.");
            int hop = sender == null ? 0 : (position?.Hop ?? 0) + 1;
            if (sender != null) await _Lineages.Guard.CheckHopAsync(tenant, sender.Id, position?.LineageId, hop, token).ConfigureAwait(false);
            if (thread != null)
            {
                if (thread.State == MessageThreadStateEnum.Closed) throw Closed(thread);
                if (thread.State == MessageThreadStateEnum.Frozen && CallerKinds.IsRun(caller))
                    throw new OrganizationRefusedException(FrozenException.ErrorCode, "Thread " + thread.Id + " is held: " + thread.ClosedReason + " A person who writes in it opens it again.");
                await _Lineages.Guard.CheckThreadSizeAsync(tenant, sender?.Id, position?.LineageId ?? thread.LineageId, thread.Id, thread.MessageCount + 1, token).ConfigureAwait(false);
                if (thread.State == MessageThreadStateEnum.Frozen && await _Database.AgentMessages.ReleaseThreadAsync(thread.Id, token).ConfigureAwait(false))
                    await _Lineages.Guard.RecordStateAsync(tenant, thread.Id, "person:" + Guid.NewGuid().ToString("N"), token).ConfigureAwait(false);
            }

            if (sender != null) await _Lineages.Guard.CheckSendRateAsync(tenant, sender.Id, position?.LineageId, since => ConsultService.SentSinceAsync(_Database, sender.Id, since, token), token).ConfigureAwait(false);

            if (thread == null)
                thread = new MessageThread { TenantId = tenant, Subject = SubjectOf(request.Subject, body), CreatedByEmployeeId = sender?.Id, CreatedByUserId = caller.UserId };
            Employee? root = sender ?? employees.FirstOrDefault();
            if (root != null) root = await new OrganizationTreeService(_Database).ReadRootAsync(tenant, root.Id, token).ConfigureAwait(false) ?? root;
            string lineageId = position?.LineageId ?? await LineageOfAsync(thread, caller, tenant, root?.Id, token).ConfigureAwait(false);
            if (thread.MessageCount == 0)
            {
                thread.LineageId = lineageId;
                await _Database.AgentMessages.CreateThreadAsync(thread, token).ConfigureAwait(false);
            }

            recipients.AddRange(employees.Select(e => new AgentMessageRecipient { EmployeeId = e.Id }));
            AgentMessage message = new AgentMessage
            {
                TenantId = tenant,
                MessageThreadId = thread.Id,
                SenderEmployeeId = sender?.Id,
                SenderUserId = caller.UserId,
                Subject = thread.Subject,
                BodyText = body,
                Urgency = request.Urgency,
                Hop = hop,
                Recipients = recipients,
                EmployeeId = sender?.Id,
                RevisionId = sender?.CurrentRevisionId,
                ExecutiveId = root?.Id,
                LineageId = lineageId,
                Duty = sender == null ? null : await DutyOfAsync(caller, token).ConfigureAwait(false),
                TriggerKind = sender == null ? WorkTriggerKindEnum.Person : WorkTriggerKindEnum.Employee
            };
            if (!await _Database.AgentMessages.AppendAsync(message, token).ConfigureAwait(false)) throw Closed(thread);
            await NameAsync(new List<AgentMessage> { message }, token).ConfigureAwait(false);
            Sent(message);
            await DeliverAsync(message, token).ConfigureAwait(false);
            if (sender != null) await CountExchangesAsync(message, sender, employees, token).ConfigureAwait(false);
            return message;
        }

        // The duty of the mission that writes, or that of a turn.
        private async Task<DutyEnum> DutyOfAsync(AuthContext caller, CancellationToken token)
        {
            Mission? mission = String.IsNullOrEmpty(caller.MissionId) ? null : await _Database.Missions.ReadAsync(caller.MissionId, token).ConfigureAwait(false);
            return mission == null ? DutyEnum.General : DutyResolver.Of(mission);
        }

        // Every message of a person in a thread belongs to one lineage, as long as it is open.
        private async Task<string> LineageOfAsync(MessageThread thread, AuthContext caller, string tenant, string? rootEmployeeId, CancellationToken token)
        {
            LineageOpening opening = new LineageOpening { TenantId = tenant, RootReference = thread.Id, RootEmployeeId = rootEmployeeId };
            if (!String.IsNullOrEmpty(caller.UserId)) opening.UserIds.Add(caller.UserId);
            return (await _Lineages.FindOrOpenAsync(opening, token).ConfigureAwait(false)).Id;
        }

        // The message that reaches the limit still goes through, and holds the thread for the next one.
        private async Task CountExchangesAsync(AgentMessage message, Employee sender, List<Employee> employees, CancellationToken token)
        {
            foreach (Employee employee in employees)
            {
                try
                {
                    await _Lineages.Guard.CountExchangeAsync(new GuardExchange
                    {
                        TenantId = message.TenantId, FromEmployeeId = sender.Id, ToEmployeeId = employee.Id, Subject = message.MessageThreadId, ThreadId = message.MessageThreadId, LineageId = message.LineageId
                    }, token).ConfigureAwait(false);
                }
                catch (GuardTrippedException trip)
                {
                    await _Database.AgentMessages.FreezeThreadAsync(message.MessageThreadId, trip.Message, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "message " + message.Id + " was sent, but the exchange with " + employee.Id + " was not counted: " + ex.Message);
                }
            }
        }

        // The message is stored by now. A recipient that cannot be reached is tried again when the Admiral starts.
        private async Task DeliverAsync(AgentMessage message, CancellationToken token)
        {
            IManagementTurns? turns = Turns;
            if (turns == null) return;
            foreach (AgentMessageRecipient recipient in message.Recipients.Where(r => r.EmployeeId != null))
            {
                try
                {
                    Employee? employee = await _Database.Employees.ReadAsync(recipient.EmployeeId!, token).ConfigureAwait(false);
                    if (employee == null) continue;
                    EmployeeInboxItem note = new EmployeeInboxItem
                    {
                        TenantId = message.TenantId ?? Constants.DefaultTenantId,
                        EmployeeId = employee.Id,
                        SenderEmployeeId = message.SenderEmployeeId,
                        SenderUserId = message.SenderUserId,
                        LineageId = message.LineageId,
                        DedupeKey = "message:" + recipient.Id,
                        Body = TextFor(message)
                    };
                    // Stored first: the turn that the note starts reads its place in the lineage from it.
                    recipient.InboxItemId = note.Id;
                    await _Database.AgentMessages.SetInboxItemAsync(recipient.Id, note.Id, token).ConfigureAwait(false);
                    if (await turns.FileAsync(employee, note, token).ConfigureAwait(false) == null) continue;
                    if (message.Urgency == InboxUrgencyEnum.Urgent && Wakes != null) await Wakes.WakeAsync(employee, message, note.Id, token).ConfigureAwait(false);
                }
                catch (GuardTrippedException ex)
                {
                    _Logging.Debug(_Header + "message " + message.Id + " wakes nobody: " + ex.Message);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "message " + message.Id + " could not be filed for " + recipient.EmployeeId + ": " + ex.ToString());
                }
            }
        }

        private static string TextFor(AgentMessage message)
        {
            string name = message.SenderName ?? "Somebody";
            return (message.Urgency == InboxUrgencyEnum.Urgent ? "An urgent message" : "A message") + " for you (" + message.Id + ", thread " + message.MessageThreadId + ") from " + (message.SenderEmployeeId == null ? "a person" : "another employee") + ":\n"
                + UntrustedContent.Wrap(UntrustedSourceEnum.EmployeeMessage, message.Subject + "\n\n" + message.BodyText, name)
                + "\nIf it needs an answer, use send_message with messageThreadId " + message.MessageThreadId + ". Do not send a message only to confirm that you read it.";
        }

        private async Task<bool> CanSeeAsync(AuthContext caller, MessageThread thread, List<AgentMessageRecipient> participants, CancellationToken token)
        {
            if (await OrganizationRecordAccess.CanSeeAsync(_Database, caller, thread.TenantId, thread.CreatedByUserId, thread.LineageId, e => participants.Any(p => p.EmployeeId == e), token).ConfigureAwait(false)) return true;
            return caller.TenantId == thread.TenantId && !String.IsNullOrEmpty(caller.UserId) && participants.Any(p => p.UserId == caller.UserId);
        }

        private async Task NameAsync(List<AgentMessage> messages, CancellationToken token)
        {
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (AgentMessage message in messages)
            {
                message.SenderName = await NameOfAsync(names, message.SenderEmployeeId, message.SenderUserId, token).ConfigureAwait(false);
                foreach (AgentMessageRecipient recipient in message.Recipients) recipient.Name = await NameOfAsync(names, recipient.EmployeeId, recipient.UserId, token).ConfigureAwait(false);
            }
        }

        private async Task<string?> NameOfAsync(Dictionary<string, string> names, string? employeeId, string? userId, CancellationToken token)
        {
            string? id = employeeId ?? userId;
            if (id == null) return null;
            if (names.TryGetValue(id, out string? known)) return known;
            string name = employeeId != null
                ? (await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false))?.Name ?? employeeId
                : PersonName.Of(await _Database.Users.ReadByIdAsync(id, token).ConfigureAwait(false), id);
            names[id] = name;
            return name;
        }

        private void Sent(AgentMessage message)
        {
            try { OnSent?.Invoke(new AgentMessageChange { Id = message.Id, TenantId = message.TenantId, MessageThreadId = message.MessageThreadId, SenderEmployeeId = message.SenderEmployeeId, LineageId = message.LineageId, Urgency = message.Urgency }); }
            catch (Exception ex) { _Logging.Debug(_Header + "event of " + message.Id + " failed: " + ex.Message); }
        }

        private static OrganizationRefusedException Closed(MessageThread thread)
        {
            return new OrganizationRefusedException(ThreadClosedCode, "Thread " + thread.Id + " is closed. Start a new one by leaving messageThreadId out.");
        }

        private static string SubjectOf(string? subject, string body)
        {
            string line = String.IsNullOrWhiteSpace(subject) ? body : subject.Trim();
            int newline = line.IndexOfAny(new[] { '\r', '\n' });
            if (newline > 0) line = line.Substring(0, newline).Trim();
            return line.Length > 200 ? line.Substring(0, 200) : line;
        }

        #endregion
    }
}

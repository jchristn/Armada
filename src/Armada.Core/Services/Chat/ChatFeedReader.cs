namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads messages, consults, assignments, findings and escalations as items of a feed.
    /// </summary>
    internal sealed class ChatFeedReader
    {
        private readonly DatabaseDriver _Database;

        internal ChatFeedReader(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        internal static string MessageKey(string messageId)
        {
            return "message:" + messageId;
        }

        internal async Task<ChatFeedItem?> MessageAsync(string id, CancellationToken token)
        {
            AgentMessage? message = await _Database.AgentMessages.ReadAsync(id, token).ConfigureAwait(false);
            if (message?.TenantId == null) return null;
            string to = await NamesAsync(message.Recipients.Select(r => r.EmployeeId), token).ConfigureAwait(false);
            if (message.Recipients.Any(r => r.UserId != null)) to += to.Length == 0 ? "a person" : " and a person";
            MessageThread? thread = await _Database.AgentMessages.ReadThreadAsync(message.MessageThreadId, token).ConfigureAwait(false);
            return new ChatFeedItem
            {
                TenantId = message.TenantId, Key = MessageKey(message.Id), LineageId = message.LineageId, EmployeeId = message.SenderEmployeeId, MessageThreadId = message.MessageThreadId,
                PersonName = message.SenderEmployeeId == null ? await WriterAsync(message.SenderUserId, token).ConfigureAwait(false) : null, Subject = thread?.Subject ?? message.BodyText,
                Concerns = message.Recipients.Select(r => r.EmployeeId).Append(message.SenderEmployeeId).ToList(), Text = "**To " + to + ":** " + message.BodyText, CreatedUtc = message.CreatedUtc
            };
        }

        internal async Task<List<ChatFeedItem>> ConsultAsync(string id, CancellationToken token)
        {
            List<ChatFeedItem> items = new List<ChatFeedItem>();
            Consult? consult = await _Database.Consults.ReadAsync(id, token).ConfigureAwait(false);
            if (consult?.TenantId == null) return items;
            string asker = await NamesAsync(new[] { consult.AskerEmployeeId }, token).ConfigureAwait(false);
            string answerer = await NamesAsync(new[] { consult.EmployeeId }, token).ConfigureAwait(false);
            List<string?> both = new List<string?> { consult.AskerEmployeeId, consult.EmployeeId };
            items.Add(new ChatFeedItem { TenantId = consult.TenantId, Key = "consult:" + id, LineageId = consult.LineageId, EmployeeId = consult.AskerEmployeeId, Concerns = both, Subject = consult.QuestionText, Text = "**Asks " + answerer + ":** " + consult.QuestionText, CreatedUtc = consult.CreatedUtc });
            if (consult.State == ConsultStateEnum.Queued || consult.State == ConsultStateEnum.Running) return items;
            bool answered = consult.State == ConsultStateEnum.Answered;
            items.Add(new ChatFeedItem
            {
                TenantId = consult.TenantId, Key = "consult:" + id + ":" + consult.State, LineageId = consult.LineageId, EmployeeId = answered ? consult.EmployeeId : consult.AskerEmployeeId, Concerns = both, Subject = consult.QuestionText,
                Text = answered ? "**Answers " + asker + ":** " + consult.AnswerText : "**Got no answer from " + answerer + ".** " + consult.ErrorText, CreatedUtc = consult.CompletedUtc ?? consult.LastUpdateUtc
            });
            return items;
        }

        internal async Task<List<ChatFeedItem>> TaskAsync(string id, CancellationToken token)
        {
            List<ChatFeedItem> items = new List<ChatFeedItem>();
            AgentTask? task = await _Database.AgentTasks.ReadAsync(id, token).ConfigureAwait(false);
            // A consult has its own items, and a person's question in an office is no work between employees.
            if (task?.TenantId == null || task.Kind == AgentTaskKindEnum.Consult) return items;
            string to = await NamesAsync(new[] { task.EmployeeId }, token).ConfigureAwait(false);
            List<string?> both = new List<string?> { task.CallerEmployeeId, task.EmployeeId };
            string? person = task.CallerEmployeeId != null ? null : task.CallerKind == AgentTaskCallerKindEnum.Peer ? await PeerAsync(task, token).ConfigureAwait(false) : await WriterAsync(task.CallerUserId, token).ConfigureAwait(false);
            items.Add(new ChatFeedItem
            {
                TenantId = task.TenantId, Key = "task:" + id, LineageId = task.LineageId, EmployeeId = task.CallerEmployeeId, PersonName = person, Concerns = both, Subject = task.Title,
                Text = (task.Kind == AgentTaskKindEnum.Question ? "**Asks " + to + ":** " : "**Gives " + to + " work:** ") + AskedText(task), CreatedUtc = task.CreatedUtc
            });
            string? end = task.State == AgentTaskStateEnum.Completed ? "Finished" : task.State == AgentTaskStateEnum.Failed ? "Could not finish" : task.State == AgentTaskStateEnum.Rejected ? "Did not take" : task.State == AgentTaskStateEnum.Canceled ? "Stopped" : null;
            if (end == null) return items;
            string? result = task.State == AgentTaskStateEnum.Completed ? task.ResultText : task.ErrorText;
            items.Add(new ChatFeedItem { TenantId = task.TenantId, Key = "task:" + id + ":" + task.State, LineageId = task.LineageId, EmployeeId = task.EmployeeId, Concerns = both, Subject = task.Title, Text = "**" + end + ":** " + task.Title + (String.IsNullOrWhiteSpace(result) ? "" : "\n\n" + result), CreatedUtc = task.CompletedUtc ?? task.LastUpdateUtc });
            return items;
        }

        internal async Task<List<ChatFeedItem>> FindingAsync(string id, CancellationToken token)
        {
            List<ChatFeedItem> items = new List<ChatFeedItem>();
            Finding? finding = await _Database.Findings.ReadAsync(id, token).ConfigureAwait(false);
            if (finding?.TenantId == null) return items;
            List<string?> both = new List<string?> { finding.AuthorEmployeeId, finding.AddresseeEmployeeId };
            string to = finding.AddresseeEmployeeId == null ? "the author" : await NamesAsync(new[] { finding.AddresseeEmployeeId }, token).ConfigureAwait(false);
            string place = finding.File == null ? "" : " (" + finding.File + (finding.Line == null ? "" : ":" + finding.Line) + ")";
            items.Add(new ChatFeedItem
            {
                TenantId = finding.TenantId, Key = "finding:" + id, LineageId = finding.LineageId, EmployeeId = finding.AuthorEmployeeId, PersonName = finding.AuthorEmployeeId == null ? await WriterAsync(finding.AuthorUserId, token).ConfigureAwait(false) : null,
                Concerns = both, Subject = finding.Scenario, Text = "**" + finding.Severity + " finding for " + to + place + ":** " + finding.Scenario, CreatedUtc = finding.CreatedUtc
            });
            if (finding.State == FindingStateEnum.Open) return items;
            bool byAddressee = finding.State == FindingStateEnum.Answered || finding.State == FindingStateEnum.Disputed;
            items.Add(new ChatFeedItem
            {
                TenantId = finding.TenantId, Key = "finding:" + id + ":" + finding.State + ":" + finding.Disposition, LineageId = finding.LineageId, EmployeeId = byAddressee ? finding.AddresseeEmployeeId : finding.AuthorEmployeeId, Concerns = both, Subject = finding.Scenario,
                Text = "**" + (byAddressee ? "On the finding" : "Finding") + " \"" + Short(finding.Scenario) + "\": " + finding.State + (finding.Disposition == null ? "" : ", " + finding.Disposition) + ".** " + (byAddressee ? finding.DispositionReason : finding.VerificationEvidence), CreatedUtc = finding.LastUpdateUtc
            });
            return items;
        }

        internal async Task<List<ChatFeedItem>> EscalationAsync(string id, CancellationToken token)
        {
            List<ChatFeedItem> items = new List<ChatFeedItem>();
            Escalation? escalation = await _Database.Escalations.ReadAsync(id, token).ConfigureAwait(false);
            if (escalation?.TenantId == null) return items;
            List<string?> all = new List<string?> { escalation.EmployeeId, escalation.HolderEmployeeId, escalation.AnsweredByEmployeeId };
            string holder = escalation.HolderEmployeeId == null ? "a person" : await NamesAsync(new[] { escalation.HolderEmployeeId }, token).ConfigureAwait(false);
            string options = String.Concat(escalation.Options.Select((o, i) => "\n" + (i + 1) + ". " + o.Label));
            items.Add(new ChatFeedItem
            {
                TenantId = escalation.TenantId, Key = "escalation:" + id + ":" + (escalation.HolderEmployeeId ?? "person"), LineageId = escalation.LineageId, EmployeeId = escalation.EmployeeId, Concerns = all, Subject = escalation.Question,
                Text = "**Needs a decision of " + holder + ":** " + escalation.Question + options, CreatedUtc = escalation.HeldSinceUtc
            });
            if (escalation.State != EscalationStateEnum.Answered) return items;
            string? option = escalation.AnswerOption is int at && at >= 0 && at < escalation.Options.Count ? escalation.Options[at].Label : null;
            items.Add(new ChatFeedItem
            {
                TenantId = escalation.TenantId, Key = "escalation:" + id + ":answered", LineageId = escalation.LineageId, EmployeeId = escalation.AnsweredByEmployeeId, Concerns = all, Subject = escalation.Question,
                PersonName = escalation.AnsweredByEmployeeId == null ? await WriterAsync(escalation.AnsweredByUserId, token).ConfigureAwait(false) : null,
                Text = "**Decides \"" + Short(escalation.Question) + "\":** " + String.Join(". ", new[] { option, escalation.AnswerText }.Where(p => !String.IsNullOrWhiteSpace(p))), CreatedUtc = escalation.AnsweredUtc ?? escalation.LastUpdateUtc
            });
            return items;
        }

        internal async Task<List<ChatFeedItem>> ReviewPassedAsync(ReviewPassedChange change, CancellationToken token)
        {
            List<ChatFeedItem> items = new List<ChatFeedItem>();
            Mission? review = await _Database.Missions.ReadAsync(change.Id, token).ConfigureAwait(false);
            if (review?.TenantId == null) return items;
            Mission? work = change.WorkMissionId == null ? null : await _Database.Missions.ReadAsync(change.WorkMissionId, token).ConfigureAwait(false);
            string author = work?.EmployeeId == null ? "its author" : await NamesAsync(new[] { work.EmployeeId }, token).ConfigureAwait(false);
            items.Add(new ChatFeedItem
            {
                TenantId = review.TenantId, Key = "review:" + review.Id, LineageId = review.LineageId, EmployeeId = review.EmployeeId, Concerns = new List<string?> { review.EmployeeId, work?.EmployeeId },
                Subject = work?.Title ?? review.Title, Text = "**Review passed:** nothing to fix in the work of " + author + ".", CreatedUtc = review.CompletedUtc ?? review.LastUpdateUtc
            });
            return items;
        }

        // What was made lately, for what the events missed while the Admiral was down.
        internal async Task<List<ChatFeedItem>> RecentAsync(string tenantId, DateTime sinceUtc, int limit, CancellationToken token)
        {
            List<ChatFeedItem> items = new List<ChatFeedItem>();
            ScopedEnumerationFilter tenant = ScopedEnumerationFilter.ForTenant(tenantId);
            foreach (AgentMessage message in (await _Database.AgentMessages.EnumeratePageAsync(Since(sinceUtc, limit), tenant, null, token).ConfigureAwait(false)).Objects)
                if (await MessageAsync(message.Id, token).ConfigureAwait(false) is ChatFeedItem item) items.Add(item);
            foreach (Consult consult in (await _Database.Consults.EnumeratePageAsync(Since(sinceUtc, limit), tenant, null, token).ConfigureAwait(false)).Objects) items.AddRange(await ConsultAsync(consult.Id, token).ConfigureAwait(false));
            foreach (AgentTask task in (await _Database.AgentTasks.EnumeratePageAsync(Since(sinceUtc, limit), tenant, null, token).ConfigureAwait(false)).Objects) items.AddRange(await TaskAsync(task.Id, token).ConfigureAwait(false));
            foreach (Finding finding in (await _Database.Findings.EnumeratePageAsync(Since(sinceUtc, limit), tenant, null, token).ConfigureAwait(false)).Objects) items.AddRange(await FindingAsync(finding.Id, token).ConfigureAwait(false));
            foreach (Escalation escalation in (await _Database.Escalations.EnumeratePageAsync(Since(sinceUtc, limit), tenant, null, token).ConfigureAwait(false)).Objects) items.AddRange(await EscalationAsync(escalation.Id, token).ConfigureAwait(false));
            return items.OrderBy(i => i.CreatedUtc).ToList();
        }

        internal static string Short(string text)
        {
            string line = text.Trim().Split('\n')[0].Trim();
            return line.Length <= 80 ? line : line.Substring(0, 80).TrimEnd() + "...";
        }

        internal async Task<string> NamesAsync(IEnumerable<string?> employeeIds, CancellationToken token)
        {
            List<string> names = new List<string>();
            foreach (string id in employeeIds.OfType<string>().Distinct(StringComparer.Ordinal)) names.Add((await _Database.Employees.ReadAsync(id, token).ConfigureAwait(false))?.Name ?? id);
            return String.Join(", ", names);
        }

        private static EnumerationQuery Since(DateTime sinceUtc, int limit)
        {
            return new EnumerationQuery { CreatedAfter = sinceUtc, MaxResults = limit, Order = EnumerationOrderEnum.CreatedDescending };
        }

        // A title that was made of the first line says nothing that the text does not.
        private static string AskedText(AgentTask task)
        {
            if (String.IsNullOrWhiteSpace(task.Instructions)) return task.Title;
            string title = task.Title.TrimEnd('.', ' ', '\u2026');
            return task.Instructions.StartsWith(title, StringComparison.Ordinal) ? task.Instructions : task.Title + "\n\n" + task.Instructions;
        }

        // An agent of another organization is no person. The work it began names it, else the request it sent.
        private async Task<string> PeerAsync(AgentTask task, CancellationToken token)
        {
            const string prefix = "peer:";
            Lineage? lineage = task.LineageId == null ? null : await _Database.Lineages.ReadAsync(task.LineageId, token).ConfigureAwait(false);
            string? peerId = lineage?.RootKind == LineageRootKindEnum.Peer ? lineage.RootReference : null;
            string? principal = peerId != null ? null : (await _Database.A2A.ReadBindingByTaskAsync(task.Id, token).ConfigureAwait(false))?.Principal;
            if (principal != null && principal.StartsWith(prefix, StringComparison.Ordinal)) peerId = principal.Substring(prefix.Length);
            A2APeer? peer = peerId == null ? null : await _Database.A2APeers.ReadAsync(peerId, token).ConfigureAwait(false);
            return peer == null || peer.TenantId != task.TenantId ? "An outside agent" : peer.Name + " (outside agent)";
        }

        private async Task<string> WriterAsync(string? userId, CancellationToken token)
        {
            return userId == null ? "A person" : PersonName.Of(await _Database.Users.ReadByIdAsync(userId, token).ConfigureAwait(false), "A person");
        }
    }
}

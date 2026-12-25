namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Voltaic.A2A;
    using A2ATask = Voltaic.A2A.AgentTask;
    using ArmadaTask = Armada.Core.Models.AgentTask;
    using TaskStatus = Voltaic.A2A.TaskStatus;
    using Artifact = Voltaic.A2A.Artifact;

    /// <summary>
    /// The task store of the A2A binding (AG-4.7) over the task record of AG-3.4. A protocol task is a binding row that points
    /// at a task record; its messages and artifacts are steps of the record's history, which a stream or a GetTask replays. A
    /// caller sees only the tasks of its own principal, and a task it may not see answers as one that does not exist. A
    /// repeated message id returns the task it made. Thread safe.
    /// </summary>
    internal sealed class ArmadaA2ATaskStore : IA2ATaskStore
    {
        private const string _Header = "[ArmadaA2ATaskStore] ";
        private const int _MaxHistory = 500;
        private const int _DefaultPageSize = 50;
        private const int _MaxPageSize = 100;
        private static readonly JsonSerializerOptions _Plain = new JsonSerializerOptions();
        private readonly DatabaseDriver _Database;
        private readonly AgentTaskService _Tasks;
        private readonly LoggingModule _Logging;
        private readonly A2AFollowers _Followers;
        private readonly ConcurrentDictionary<string, PendingTask> _Pending = new ConcurrentDictionary<string, PendingTask>(StringComparer.Ordinal);

        internal ArmadaA2ATaskStore(DatabaseDriver database, AgentTaskService tasks, A2AFollowers followers, LoggingModule logging)
        {
            _Followers = followers ?? throw new ArgumentNullException(nameof(followers));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <inheritdoc />
        public Task<A2ATask?> GetTaskAsync(string taskId, CancellationToken token = default)
        {
            return GetTaskAsync(taskId, A2ACallContext.Host, token);
        }

        /// <inheritdoc />
        public Task SaveTaskAsync(string taskId, A2ATask task, CancellationToken token = default)
        {
            return SaveTaskAsync(taskId, task, A2ACallContext.Host, token);
        }

        /// <inheritdoc />
        public Task DeleteTaskAsync(string taskId, CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<ListTasksResponse> ListTasksAsync(ListTasksRequest request, CancellationToken token = default)
        {
            return ListTasksAsync(request, A2ACallContext.Host, token);
        }

        /// <inheritdoc />
        public async Task<A2ATask?> GetTaskAsync(string taskId, A2ACallContext context, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (String.IsNullOrEmpty(taskId)) return null;
            if (_Pending.TryGetValue(PendingKey(context.AgentId, taskId), out PendingTask? pending))
                return context.IsHost || pending.Principal == context.Principal ? pending.Task.Clone() : null;
            A2ATaskBinding? binding = await _Database.A2A.ReadBindingAsync(context.AgentId, taskId, token).ConfigureAwait(false);
            if (binding == null || !MaySee(binding, context)) return null;
            return await BuildAsync(binding, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task SaveTaskAsync(string taskId, A2ATask task, A2ACallContext context, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(context);
            A2ATaskBinding? binding = await _Database.A2A.ReadBindingAsync(context.AgentId, taskId, token).ConfigureAwait(false);
            if (binding == null)
            {
                // Saved before the handler made its record (returnImmediately): kept until the handler adopts it.
                _Pending[PendingKey(context.AgentId, taskId)] = new PendingTask(task.Clone(), context.Principal);
                return;
            }

            if (!MaySee(binding, context)) return;
            await WriteAsync(binding, task, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task DeleteTaskAsync(string taskId, A2ACallContext context, CancellationToken token)
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public async Task<ListTasksResponse> ListTasksAsync(ListTasksRequest request, A2ACallContext context, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(context);
            int offset = 0;
            if (!String.IsNullOrEmpty(request.PageToken) && (!Int32.TryParse(request.PageToken, NumberStyles.None, CultureInfo.InvariantCulture, out offset) || offset < 0))
                throw A2AProtocolException.InvalidParams("pageToken is not one this server gave out. Start again without it.");
            if (request.PageSize.HasValue && (request.PageSize.Value < 1 || request.PageSize.Value > _MaxPageSize))
                throw A2AProtocolException.InvalidParams("pageSize is between 1 and " + _MaxPageSize + ".");
            if (request.HistoryLength.HasValue && request.HistoryLength.Value < 0) throw A2AProtocolException.InvalidParams("historyLength must not be negative.");
            int size = request.PageSize ?? _DefaultPageSize;
            A2ATaskBindingPage page = await _Database.A2A.EnumerateBindingsAsync(new A2ATaskBindingQuery
            {
                AgentId = context.AgentId,
                ScopeToPrincipal = !context.IsHost,
                Principal = context.Principal,
                ContextId = String.IsNullOrEmpty(request.ContextId) ? null : request.ContextId,
                State = request.Status.HasValue && request.Status.Value != TaskState.Unspecified ? A2AStateMapping.FromProtocol(request.Status.Value) : null,
                ChangedAfterUtc = request.StatusTimestampAfter?.UtcDateTime,
                Offset = offset,
                Limit = size
            }, token).ConfigureAwait(false);

            ListTasksResponse response = new ListTasksResponse { PageSize = size, TotalSize = page.Total };
            foreach (A2ATaskBinding binding in page.Bindings)
            {
                A2ATask built = (await BuildAsync(binding, token).ConfigureAwait(false)).WithHistoryTrimmedTo(request.HistoryLength);
                if (request.IncludeArtifacts != true) built.Artifacts = null;
                response.Tasks.Add(built);
            }

            int next = offset + page.Bindings.Count;
            response.NextPageToken = next < page.Total ? next.ToString(CultureInfo.InvariantCulture) : String.Empty;
            return response;
        }

        /// <inheritdoc />
        public async Task<string?> ClaimMessageAsync(string messageId, string taskId, A2ACallContext context, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(context);
            A2AAgentIds.TryParse(context.AgentId, out string tenantId, out string _);
            return await _Database.A2A.ClaimMessageAsync(ClaimKey(context, messageId), tenantId.Length == 0 ? null : tenantId, taskId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task ReleaseMessageAsync(string messageId, string taskId, A2ACallContext context, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(context);
            return _Database.A2A.ReleaseMessageAsync(ClaimKey(context, messageId), taskId, token);
        }

        // The handler made the task record and its binding: what Voltaic saved before that is written now.
        internal async Task AdoptAsync(A2ATaskBinding binding, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(binding);
            if (_Pending.TryRemove(PendingKey(binding.AgentId, binding.ProtocolTaskId), out PendingTask? pending))
                await WriteAsync(binding, pending.Task, token).ConfigureAwait(false);
        }

        // The task as the protocol shows it.
        internal async Task<A2ATask> BuildAsync(A2ATaskBinding binding, CancellationToken token)
        {
            ArmadaTask? record = null;
            if (!_Followers.IsFollowing(binding.TaskId))
            {
                record = await _Database.AgentTasks.ReadAsync(binding.TaskId, token).ConfigureAwait(false);
                if (record != null && record.State != binding.ProtocolState)
                {
                    // The binding may have been read before the save that ended the following (a handler's last state, as
                    // Rejected with its armadaCode). That save is in the database by now: read the binding again.
                    A2ATaskBinding? fresh = await _Database.A2A.ReadBindingAsync(binding.AgentId, binding.ProtocolTaskId, token).ConfigureAwait(false);
                    if (fresh != null && String.Equals(fresh.TaskId, binding.TaskId, StringComparison.Ordinal)) binding = fresh;
                }
            }

            A2AStoredState state = ReadState(binding);
            A2ATask task = new A2ATask
            {
                Id = binding.ProtocolTaskId,
                ContextId = binding.ContextId,
                Status = new TaskStatus
                {
                    State = A2AStateMapping.ToProtocol(binding.ProtocolState),
                    Timestamp = state.StatusTimestamp ?? new DateTimeOffset(DateTime.SpecifyKind(binding.LastUpdateUtc, DateTimeKind.Utc)),
                    Message = Parse<Message>(state.StatusMessageJson)
                },
                History = new List<Message>(),
                Artifacts = new List<Artifact>(),
                Metadata = Parse<Dictionary<string, object?>>(state.TaskMetadataJson)
            };

            // Nobody follows the record now (the Admiral restarted, or the task waits): the record is the truth.
            if (record != null && record.State != binding.ProtocolState)
            {
                task.Status.State = A2AStateMapping.ToProtocol(record.State);
                task.Status.Timestamp = new DateTimeOffset(DateTime.SpecifyKind(record.LastUpdateUtc, DateTimeKind.Utc));
                string? said = record.State == AgentTaskStateEnum.Completed ? record.ResultText : AgentTaskStates.IsFinal(record.State) ? record.ErrorText : null;
                task.Status.Message = said == null ? null : new Message { Role = Role.Agent, MessageId = "status-" + record.Id + "-" + record.State, TaskId = task.Id, ContextId = task.ContextId, Parts = new List<Part> { Part.FromText(said) } };
            }

            foreach (AgentTaskEvent step in await _Database.A2A.EnumeratePayloadEventsAsync(binding.TaskId, _MaxHistory, token).ConfigureAwait(false))
            {
                if (step.Kind == AgentTaskEventKindEnum.Message)
                {
                    Message? message = Parse<Message>(step.Payload);
                    if (message != null) task.History.Add(message);
                }
                else if (step.Kind == AgentTaskEventKindEnum.Artifact)
                {
                    Artifact? artifact = Parse<Artifact>(step.Payload);
                    if (artifact == null) continue;
                    int at = task.Artifacts.FindIndex(a => a.ArtifactId == artifact.ArtifactId);
                    if (at >= 0) task.Artifacts[at] = artifact;
                    else task.Artifacts.Add(artifact);
                }
            }

            return task;
        }

        private async Task WriteAsync(A2ATaskBinding binding, A2ATask task, CancellationToken token)
        {
            ArmadaTask? record = await _Database.AgentTasks.ReadAsync(binding.TaskId, token).ConfigureAwait(false);
            if (record == null) return;

            List<AgentTaskEvent> stored = await _Database.A2A.EnumeratePayloadEventsAsync(binding.TaskId, _MaxHistory, token).ConfigureAwait(false);
            HashSet<string> messageIds = new HashSet<string>(stored.Where(e => e.Kind == AgentTaskEventKindEnum.Message).Select(e => Parse<Message>(e.Payload)?.MessageId ?? String.Empty), StringComparer.Ordinal);
            Dictionary<string, string> artifacts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (AgentTaskEvent step in stored.Where(e => e.Kind == AgentTaskEventKindEnum.Artifact))
            {
                Artifact? artifact = Parse<Artifact>(step.Payload);
                if (artifact != null) artifacts[artifact.ArtifactId] = step.Payload!;
            }

            foreach (Message message in task.History ?? new List<Message>())
            {
                if (String.IsNullOrEmpty(message.MessageId) || !messageIds.Add(message.MessageId)) continue;
                await _Database.A2A.AddPayloadEventAsync(record, AgentTaskEventKindEnum.Message, (message.Role == Role.User ? "Caller: " : "Employee: ") + Clip(TextOf(message.Parts)), Write(message), token).ConfigureAwait(false);
            }

            foreach (Artifact artifact in task.Artifacts ?? new List<Artifact>())
            {
                string json = Write(artifact);
                if (artifacts.TryGetValue(artifact.ArtifactId, out string? before) && before == json) continue;
                await _Database.A2A.AddPayloadEventAsync(record, AgentTaskEventKindEnum.Artifact, "Artifact " + (artifact.Name ?? artifact.ArtifactId) + ": " + Clip(TextOf(artifact.Parts)), json, token).ConfigureAwait(false);
            }

            // Voltaic saves a task it accepted as Submitted; a task that already moved on keeps its state.
            AgentTaskStateEnum announced = A2AStateMapping.FromProtocol(task.Status.State);
            if (announced == AgentTaskStateEnum.Submitted && binding.ProtocolState != AgentTaskStateEnum.Submitted) announced = binding.ProtocolState;
            binding.ProtocolState = announced;
            binding.Metadata = JsonSerializer.Serialize(new A2AStoredState
            {
                TaskMetadataJson = task.Metadata == null || task.Metadata.Count == 0 ? null : Write(task.Metadata),
                StatusMessageJson = task.Status.Message == null ? null : Write(task.Status.Message),
                StatusTimestamp = task.Status.Timestamp
            }, _Plain);
            await _Database.A2A.UpdateBindingAsync(binding, token).ConfigureAwait(false);
            _Followers.Saved(binding.TaskId, announced);

            // An end the protocol announced that the record has not reached: the handler that ran the task failed.
            if (AgentTaskStates.IsFinal(announced) && !AgentTaskStates.IsFinal(record.State))
            {
                string why = TextOf(task.Status.Message?.Parts) ?? "The A2A handler stopped.";
                if (announced == AgentTaskStateEnum.Canceled) await _Tasks.CancelTaskAsync(record, why, token).ConfigureAwait(false);
                else await _Tasks.FailTaskAsync(record, why, token).ConfigureAwait(false);
                _Logging.Debug(_Header + "task " + record.Id + " ended " + announced + " by the protocol");
            }
        }

        private static bool MaySee(A2ATaskBinding binding, A2ACallContext context)
        {
            return context.IsHost || String.Equals(binding.Principal, context.Principal, StringComparison.Ordinal);
        }

        private static A2AStoredState ReadState(A2ATaskBinding binding)
        {
            if (String.IsNullOrEmpty(binding.Metadata)) return new A2AStoredState();
            try { return JsonSerializer.Deserialize<A2AStoredState>(binding.Metadata, _Plain) ?? new A2AStoredState(); }
            catch (JsonException) { return new A2AStoredState(); }
        }

        internal static string? TextOf(List<Part>? parts)
        {
            if (parts == null) return null;
            string text = String.Join("\n", parts.Where(p => !String.IsNullOrEmpty(p.Text)).Select(p => p.Text!.Trim()));
            return text.Length == 0 ? null : text;
        }

        private static string? Clip(string? text)
        {
            if (text == null) return null;
            return text.Length > 500 ? text.Substring(0, 500) : text;
        }

        private static string Write<T>(T value)
        {
            return JsonSerializer.Serialize(value, A2AJson.DefaultOptions);
        }

        private static T? Parse<T>(string? json) where T : class
        {
            if (String.IsNullOrEmpty(json)) return null;
            try { return JsonSerializer.Deserialize<T>(json, A2AJson.DefaultOptions); }
            catch (JsonException) { return null; }
        }

        private static string PendingKey(string agentId, string taskId)
        {
            return agentId + "\n" + taskId;
        }

        private static string ClaimKey(A2ACallContext context, string messageId)
        {
            string raw = context.AgentId.Length + ":" + context.AgentId + "|" + (context.Principal == null ? "-" : "+" + context.Principal) + "|" + messageId;
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();
        }

        private sealed class PendingTask
        {
            internal PendingTask(A2ATask task, string? principal)
            {
                Task = task;
                Principal = principal;
            }

            internal A2ATask Task { get; }

            internal string? Principal { get; }
        }
    }
}

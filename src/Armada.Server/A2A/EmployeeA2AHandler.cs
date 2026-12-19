namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Ask;
    using Voltaic.A2A;
    using ArmadaTask = Armada.Core.Models.AgentTask;
    using TaskStatus = Voltaic.A2A.TaskStatus;
    using Artifact = Voltaic.A2A.Artifact;

    /// <summary>
    /// The A2A handler of one employee (AG-4.8, AG-4.10). Every request becomes a task record through
    /// <see cref="Armada.Core.Services.AgentTaskService.SubmitAsync"/>, the one way an outside caller makes a task (AG-4.18):
    /// a question to an executive or a manager is a turn in the conversation its context names; a question to a contributor
    /// is answered in a turn too, until AG-3.7's read-only launch is wired in; a request that names a vessel is a mission under
    /// the employee's duty; a frozen employee or one with no duty that fits is rejected with the reason. The handler then
    /// follows the record and turns each change into a protocol event, until the task ends or waits for someone.
    /// </summary>
    internal sealed class EmployeeA2AHandler : IA2AAgentHandler
    {
        private static readonly TimeSpan _Poll = TimeSpan.FromSeconds(1);
        private readonly A2AServices _Services;
        private readonly string _EmployeeId;

        internal EmployeeA2AHandler(A2AServices services, string employeeId)
        {
            _Services = services ?? throw new ArgumentNullException(nameof(services));
            _EmployeeId = employeeId ?? throw new ArgumentNullException(nameof(employeeId));
        }

        /// <inheritdoc />
        public async Task ExecuteAsync(A2ARequestContext context, A2AAgentEventQueue eventQueue, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(eventQueue);
            A2ACaller caller = _Services.Callers.Of(context.Call) ?? throw A2AErrors.Refusal(A2AErrorCode.InvalidRequest, "Authentication required.", "NotAuthorized");
            A2ATelemetry.Request("SendMessage");
            if (!String.IsNullOrEmpty(context.TaskId)) A2ATrace.Remember(context.TaskId);

            try
            {
                if (context.IsContinuation) await ContinueAsync(context, eventQueue, caller, token).ConfigureAwait(false);
                else await StartAsync(context, eventQueue, caller, token).ConfigureAwait(false);
            }
            catch (A2AProtocolException ex) when (ex.ErrorData is List<A2AErrorInfo> details && details.Count > 0)
            {
                caller.Refusal = details[0];
                throw;
            }
        }

        private async Task StartAsync(A2ARequestContext context, A2AAgentEventQueue eventQueue, A2ACaller caller, CancellationToken token)
        {
            Employee employee = await _Services.Database.Employees.ReadAsync(_EmployeeId, token).ConfigureAwait(false)
                ?? throw A2AErrors.Refusal(A2AErrorCode.InvalidRequest, "Agent not found.", "NotFound");
            bool fromPeer = caller.Kind == AgentTaskCallerKindEnum.Peer;
            if (fromPeer && !await _Services.Peers.MayAskAsync(caller, employee, token).ConfigureAwait(false))
                throw A2AErrors.Refusal(A2AErrorCode.InvalidRequest, "This peer may not ask " + employee.Name + ".", "NotExposed");

            string text = A2AMessageText.Read(context.Message.Parts);
            A2AMessageOptions options = OptionsOf(context);
            LineagePosition? position = null;
            if (fromPeer)
            {
                PeerAdmission admission = await _Services.Peers.AdmitAsync(caller, employee, token).ConfigureAwait(false);
                if (!admission.Allowed)
                    throw A2AErrors.Refusal(A2AErrorCode.InvalidRequest, admission.Message ?? "This peer may not send a task now.", admission.Code ?? "Forbidden");
                List<string> references = new List<string>(context.Message.ReferenceTaskIds ?? new List<string>());
                if (!String.IsNullOrEmpty(options.Chain?.LineageId)) references.Add(options.Chain.LineageId);
                try
                {
                    position = await _Services.Peers.PlaceAsync(caller, employee, options.Chain?.Hop ?? options.Hop, context.ContextId, references, token).ConfigureAwait(false);
                }
                catch (GuardTrippedException ex)
                {
                    A2ATelemetry.Task("rejected");
                    throw A2AErrors.Refusal(A2AErrorCode.InvalidRequest, ex.Message, "GuardTripped");
                }
                catch (FrozenException)
                {
                    // The reason of a freeze is the organization's own; a peer is not told it.
                    A2ATelemetry.Task("rejected");
                    throw A2AErrors.Refusal(A2AErrorCode.InvalidRequest, employee.Name + " is frozen and takes no requests.", "Frozen");
                }
            }

            string? conversationId = await EarlierConversationAsync(context, token).ConfigureAwait(false);
            string taskId = Constants.IdGenerator.GenerateKSortable(Constants.AgentTaskIdPrefix, 24);
            List<Armada.Core.Models.Artifact> files = await _Services.Files.StoreAsync(caller, context.Message, taskId, position?.LineageId, token).ConfigureAwait(false);
            text = A2AFileParts.Describe(text, context.Message, files);
            AssignWorkResult result = await _Services.Tasks.SubmitAsync(caller.Auth, new AgentTaskSubmission
            {
                TaskId = taskId,
                EmployeeId = employee.Id,
                CallerKind = caller.Kind,
                ContextId = context.ContextId,
                ConversationId = conversationId,
                Text = text,
                Title = options.Title,
                VesselId = options.VesselId,
                Hop = position != null ? Math.Max(0, position.Hop - 1) : Math.Max(0, options.Chain?.Hop ?? options.Hop ?? 0),
                LineageId = position?.LineageId,
                Depth = position?.Depth ?? 1
            }, token).ConfigureAwait(false);

            if (result.Task == null || result.Task.State == AgentTaskStateEnum.Rejected) await _Services.Files.DiscardAsync(caller, files).ConfigureAwait(false);
            ArmadaTask record = result.Task ?? throw Refusal(result);
            if (fromPeer) await _Services.Peers.TaskCreatedAsync(caller, record, token).ConfigureAwait(false);
            A2ATaskBinding binding = new A2ATaskBinding
            {
                TaskId = record.Id,
                ProtocolTaskId = context.TaskId,
                TenantId = record.TenantId,
                AgentId = context.Call.AgentId,
                Principal = caller.Principal,
                ContextId = context.ContextId,
                Binding = context.Call.Binding,
                ProtocolState = AgentTaskStateEnum.Submitted
            };

            using A2AFollowers.Follower follower = _Services.Followers.Follow(record.Id);
            await _Services.Database.A2A.CreateBindingAsync(binding, token).ConfigureAwait(false);
            await _Services.Store.AdoptAsync(binding, token).ConfigureAwait(false);
            A2ATelemetry.Task(record.State == AgentTaskStateEnum.Rejected ? "rejected" : "accepted");

            if (record.State == AgentTaskStateEnum.Rejected)
            {
                _Services.Followers.Expect(record.Id, AgentTaskStateEnum.Rejected);
                await OpenStreamAsync(context, eventQueue, binding, token).ConfigureAwait(false);
                await StatusAsync(eventQueue, context, TaskState.Rejected, record.ErrorText ?? result.Message, result.Code ?? "Forbidden", token).ConfigureAwait(false);
                return;
            }

            if (!await OpenStreamAsync(context, eventQueue, binding, token).ConfigureAwait(false))
                await StatusAsync(eventQueue, context, TaskState.Submitted, null, null, token).ConfigureAwait(false);
            await FollowAsync(context, eventQueue, follower, AgentTaskStateEnum.Submitted, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task CancelAsync(A2ARequestContext context, A2AAgentEventQueue eventQueue, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(eventQueue);
            A2ATelemetry.Request("CancelTask");
            A2ATaskBinding binding = await _Services.Database.A2A.ReadBindingAsync(context.Call.AgentId, context.TaskId, token).ConfigureAwait(false)
                ?? throw A2AProtocolException.TaskNotFound(context.TaskId);
            ArmadaTask? record = await _Services.Database.AgentTasks.ReadAsync(binding.TaskId, token).ConfigureAwait(false);
            if (record == null) throw A2AProtocolException.TaskNotFound(context.TaskId);
            if (AgentTaskStates.IsFinal(record.State)) throw A2AErrors.Refusal(A2AErrorCode.TaskNotCancelable, "The task has ended " + record.State + ".", "Conflict");
            _Services.Followers.Expect(record.Id, AgentTaskStateEnum.Canceled);
            await _Services.Tasks.CancelTaskAsync(record, "The caller cancelled it over A2A.", token).ConfigureAwait(false);
            await StatusAsync(eventQueue, context, TaskState.Canceled, "Cancelled.", null, token).ConfigureAwait(false);
        }

        private async Task ContinueAsync(A2ARequestContext context, A2AAgentEventQueue queue, A2ACaller caller, CancellationToken token)
        {
            A2ATaskBinding binding = await _Services.Database.A2A.ReadBindingAsync(context.Call.AgentId, context.TaskId, token).ConfigureAwait(false)
                ?? throw A2AProtocolException.TaskNotFound(context.TaskId);
            ArmadaTask record = await _Services.Database.AgentTasks.ReadAsync(binding.TaskId, token).ConfigureAwait(false)
                ?? throw A2AProtocolException.TaskNotFound(context.TaskId);
            using A2AFollowers.Follower follower = _Services.Followers.Follow(record.Id);

            if (caller.IsResume)
            {
                await FollowAsync(context, queue, follower, binding.ProtocolState, token).ConfigureAwait(false);
                return;
            }

            string text = A2AMessageText.Read(context.Message.Parts);
            if (record.State == AgentTaskStateEnum.InputRequired || record.State == AgentTaskStateEnum.AuthRequired) await OpenStreamAsync(context, queue, binding, token).ConfigureAwait(false);
            if (record.State == AgentTaskStateEnum.InputRequired && !String.IsNullOrEmpty(binding.ProposalId) && _Services.Decisions != null && IsDecision(text, out bool approve))
            {
                AskProposalDecision decision = approve
                    ? await _Services.Decisions.ApproveAsync(caller.Auth, null, binding.ProposalId, "Decided over A2A", token).ConfigureAwait(false)
                    : await _Services.Decisions.DenyAsync(caller.Auth, null, binding.ProposalId, "Decided over A2A", token).ConfigureAwait(false);
                if (decision.StatusCode >= 300)
                {
                    await StatusAsync(queue, context, TaskState.InputRequired, decision.Message ?? "The decision was refused.", decision.Code ?? "AuthorityRequired", token).ConfigureAwait(false);
                    return;
                }

                if (decision.Proposal != null) await _Services.Tasks.OnProposalDecidedAsync(decision.Proposal, token).ConfigureAwait(false);
                await FollowAsync(context, queue, follower, AgentTaskStateEnum.InputRequired, token).ConfigureAwait(false);
                return;
            }

            if (record.State == AgentTaskStateEnum.AuthRequired)
            {
                // Only the employee's own people decide; nothing the caller says moves the task.
                await StatusAsync(queue, context, TaskState.AuthRequired, AgentTaskService.AuthRequiredText, "WaitingForApprover", token).ConfigureAwait(false);
                return;
            }

            if (record.State == AgentTaskStateEnum.InputRequired)
            {
                List<Armada.Core.Models.Artifact> files = await _Services.Files.StoreAsync(caller, context.Message, record.Id, record.LineageId, token).ConfigureAwait(false);
                text = A2AFileParts.Describe(text, context.Message, files);
                if (await _Services.Tasks.ContinueAsync(record.Id, text, token).ConfigureAwait(false) == null)
                    throw A2AErrors.Refusal(A2AErrorCode.UnsupportedOperation, "The task cannot take an answer now.", "Conflict");
                await FollowAsync(context, queue, follower, AgentTaskStateEnum.InputRequired, token).ConfigureAwait(false);
                return;
            }

            throw A2AErrors.Refusal(A2AErrorCode.UnsupportedOperation, "The task is " + record.State + " and does not wait for a message. Follow it with SubscribeToTask or GetTask.", "Conflict");
        }

        // A stream begins with the task (A2A 1.0, 3.1.2). An answer that is not streamed is the task anyway.
        private async Task<bool> OpenStreamAsync(A2ARequestContext context, A2AAgentEventQueue queue, A2ATaskBinding binding, CancellationToken token)
        {
            if (!context.StreamingResponse) return false;
            Voltaic.A2A.AgentTask task = await _Services.Store.BuildAsync(binding, token).ConfigureAwait(false);
            task.History ??= new List<Message>();
            if (task.History.All(m => m.MessageId != context.Message.MessageId)) task.History.Add(context.Message);
            await queue.WriteAsync(new StreamResponse { Task = task }, token).ConfigureAwait(false);
            return true;
        }

        private async Task FollowAsync(A2ARequestContext context, A2AAgentEventQueue queue, A2AFollowers.Follower follower, AgentTaskStateEnum announced, CancellationToken token)
        {
            while (true)
            {
                ArmadaTask? record = await _Services.Database.AgentTasks.ReadAsync(follower.TaskId, token).ConfigureAwait(false);
                if (record == null)
                {
                    await StatusAsync(queue, context, TaskState.Failed, "The task record is gone.", "NotFound", token).ConfigureAwait(false);
                    return;
                }

                if (record.State != announced)
                {
                    _Services.Followers.Expect(record.Id, record.State);
                    await AnnounceAsync(context, queue, record, token).ConfigureAwait(false);
                    announced = record.State;
                    if (AgentTaskStates.IsFinal(announced) || A2AStateMapping.IsInterrupted(announced))
                    {
                        A2ATelemetry.Task(announced.ToString().ToLowerInvariant());
                        return;
                    }
                }

                await follower.WaitAsync(_Poll, token).ConfigureAwait(false);
            }
        }

        private async Task AnnounceAsync(A2ARequestContext context, A2AAgentEventQueue queue, ArmadaTask record, CancellationToken token)
        {
            switch (record.State)
            {
                case AgentTaskStateEnum.Completed:
                    List<Part> parts = await _Services.Files.ResultPartsAsync(record, _Services.Database, token).ConfigureAwait(false);
                    if (!String.IsNullOrWhiteSpace(record.ResultText)) parts.Insert(0, Part.FromText(record.ResultText));
                    if (parts.Count > 0)
                    {
                        await queue.WriteAsync(new StreamResponse
                        {
                            ArtifactUpdate = new TaskArtifactUpdateEvent
                            {
                                TaskId = context.TaskId,
                                ContextId = context.ContextId,
                                Artifact = new Artifact { ArtifactId = "result", Name = "Result", Parts = parts },
                                LastChunk = true
                            }
                        }, token).ConfigureAwait(false);
                    }

                    await StatusAsync(queue, context, TaskState.Completed, record.ResultText ?? "Done.", null, token).ConfigureAwait(false);
                    return;
                case AgentTaskStateEnum.Failed:
                case AgentTaskStateEnum.Canceled:
                case AgentTaskStateEnum.Rejected:
                    await StatusAsync(queue, context, A2AStateMapping.ToProtocol(record.State), record.ErrorText ?? record.State.ToString(), null, token).ConfigureAwait(false);
                    return;
                case AgentTaskStateEnum.InputRequired:
                case AgentTaskStateEnum.AuthRequired:
                    string waiting = await LastStepAsync(record, token).ConfigureAwait(false) ?? AgentTaskService.AuthRequiredText;
                    string said = String.IsNullOrWhiteSpace(record.ResultText) ? waiting : record.ResultText.Trim() + "\n\n" + waiting;
                    await StatusAsync(queue, context, A2AStateMapping.ToProtocol(record.State), said, record.State == AgentTaskStateEnum.AuthRequired ? "WaitingForApprover" : "WaitingForApproval", token).ConfigureAwait(false);
                    return;
                default:
                    await StatusAsync(queue, context, A2AStateMapping.ToProtocol(record.State), null, null, token).ConfigureAwait(false);
                    return;
            }
        }

        private async Task<string?> LastStepAsync(ArmadaTask record, CancellationToken token)
        {
            List<AgentTaskEvent> steps = await _Services.Database.AgentTasks.EnumerateEventsAsync(record.Id, 200, token).ConfigureAwait(false);
            return steps.Where(s => s.Kind == AgentTaskEventKindEnum.State && s.State == record.State).OrderByDescending(s => s.Sequence).Select(s => s.Text).FirstOrDefault();
        }

        private async Task<string?> EarlierConversationAsync(A2ARequestContext context, CancellationToken token)
        {
            if (context.Message.ContextId == null) return null;
            A2ATaskBindingPage earlier = await _Services.Database.A2A.EnumerateBindingsAsync(new A2ATaskBindingQuery
            {
                AgentId = context.Call.AgentId,
                ScopeToPrincipal = true,
                Principal = context.Call.Principal,
                ContextId = context.ContextId,
                Limit = 1
            }, token).ConfigureAwait(false);
            A2ATaskBinding? first = earlier.Bindings.FirstOrDefault();
            if (first == null) return null;
            ArmadaTask? task = await _Services.Database.AgentTasks.ReadAsync(first.TaskId, token).ConfigureAwait(false);
            return task?.ConversationId;
        }

        private static async Task StatusAsync(A2AAgentEventQueue queue, A2ARequestContext context, TaskState state, string? text, string? code, CancellationToken token)
        {
            Message? message = text == null ? null : new Message
            {
                Role = Role.Agent,
                MessageId = Guid.NewGuid().ToString("N"),
                TaskId = context.TaskId,
                ContextId = context.ContextId,
                Parts = new List<Part> { Part.FromText(text) },
                Metadata = code == null ? null : new Dictionary<string, object?> { ["armadaCode"] = code }
            };
            await queue.WriteAsync(new StreamResponse
            {
                StatusUpdate = new TaskStatusUpdateEvent
                {
                    TaskId = context.TaskId,
                    ContextId = context.ContextId,
                    Status = new TaskStatus { State = state, Timestamp = DateTimeOffset.UtcNow, Message = message },
                    Metadata = code == null ? null : new Dictionary<string, object?> { ["armadaCode"] = code }
                }
            }, token).ConfigureAwait(false);
        }

        private static A2AMessageOptions OptionsOf(A2ARequestContext context)
        {
            Dictionary<string, object?> merged = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (Dictionary<string, object?>? source in new[] { context.Metadata, context.Message.Metadata })
            {
                if (source == null) continue;
                foreach (KeyValuePair<string, object?> item in source) merged[item.Key] = item.Value;
            }

            if (merged.Count == 0) return new A2AMessageOptions();
            try
            {
                return JsonSerializer.Deserialize<A2AMessageOptions>(JsonSerializer.Serialize(merged, A2AJson.DefaultOptions), A2AJson.DefaultOptions) ?? new A2AMessageOptions();
            }
            catch (JsonException)
            {
                throw A2AErrors.Refusal(A2AErrorCode.InvalidParams, "The message metadata is not what Armada reads: vesselId and title are strings, hop is a number, armada.dev is an object.", "InvalidArgument");
            }
        }

        private static bool IsDecision(string text, out bool approve)
        {
            string word = text.Trim().Split(new[] { ' ', '\n', '.', ',', '!' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.ToLowerInvariant() ?? String.Empty;
            approve = word == "approve" || word == "approved" || word == "yes";
            return approve || word == "deny" || word == "denied" || word == "no";
        }

        private static A2AProtocolException Refusal(AssignWorkResult result)
        {
            string code = result.Code ?? (result.Status == EmployeeWriteStatusEnum.NotFound ? "NotFound" : result.Status == EmployeeWriteStatusEnum.Forbidden ? "AuthorityRequired" : "InvalidArgument");
            A2AErrorCode kind = result.Status == EmployeeWriteStatusEnum.Invalid ? A2AErrorCode.InvalidParams : A2AErrorCode.InvalidRequest;
            return A2AErrors.Refusal(kind, String.IsNullOrEmpty(result.Message) ? "The request was refused." : result.Message, code);
        }
    }
}

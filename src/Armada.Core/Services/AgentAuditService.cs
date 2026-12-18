namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Channels;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// The one writer and reader of the agent audit. A call that changes something is written before it runs and completed
    /// after it, so a crash leaves a row that says Started. A call that only reads is queued and written in the background,
    /// because an agent makes many of them and none of them needs to wait for a disk.
    /// </summary>
    public sealed class AgentAuditService : IAsyncDisposable
    {
        #region Public-Members

        /// <summary>
        /// Most acts <see cref="ReadMadeByRunAsync"/> returns.
        /// </summary>
        public const int MaxRunActs = 1000;

        /// <summary>
        /// Most acts one export holds.
        /// </summary>
        public const int MaxExportActs = 50000;

        #endregion

        #region Private-Members

        private const int _QueueLength = 4096;
        private const int _BatchSize = 200;
        private const string _Header = "[AgentAuditService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly Channel<AgentAuditQueueItem> _Queue;
        private readonly Task _Writer;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate, and start the background writer.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public AgentAuditService(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            // A full queue makes the caller wait: a row is never dropped to save time.
            _Queue = Channel.CreateBounded<AgentAuditQueueItem>(new BoundedChannelOptions(_QueueLength) { FullMode = BoundedChannelFullMode.Wait, SingleReader = true });
            _Writer = Task.Run(WriteQueueAsync);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether calls of a caller are audited.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>True for an employee.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="caller"/> is null.</exception>
        public static bool Audits(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return !String.IsNullOrEmpty(caller.EmployeeId);
        }

        /// <summary>
        /// Run an agent's call and record it. A change that cannot be recorded is not made.
        /// </summary>
        /// <param name="caller">The agent.</param>
        /// <param name="tool">Tool it called.</param>
        /// <param name="operation">What the tool does.</param>
        /// <param name="argumentsJson">Arguments, read for the identifier they name and never stored.</param>
        /// <param name="summary">Builds one line that says what was asked, or null.</param>
        /// <param name="call">Runs the call.</param>
        /// <returns>The answer of the call, or a refusal when it could not be recorded.</returns>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public async Task<object> RunAsync(AuthContext caller, string tool, ResourceOperationEnum operation, string? argumentsJson, Func<string>? summary, Func<Task<object>> call)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrEmpty(tool)) throw new ArgumentNullException(nameof(tool));
            ArgumentNullException.ThrowIfNull(call);

            bool readOnly = operation == ResourceOperationEnum.Read;
            AgentAct act = new AgentAct
            {
                TenantId = caller.TenantId,
                EmployeeId = caller.EmployeeId,
                UserId = caller.UserId,
                RunTokenId = caller.RunTokenId,
                TurnId = caller.TurnId,
                MissionId = caller.MissionId,
                LineageId = caller.LineageId,
                Tool = tool,
                ReadOnly = readOnly,
                SubjectId = RecordIdReader.FromArguments(argumentsJson),
                Summary = readOnly ? null : Limit(summary?.Invoke())
            };

            if (!readOnly)
            {
                try
                {
                    await _Database.AgentActs.CreateAsync(new[] { act }).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "refused " + tool + " of " + act.EmployeeId + " because it could not be recorded: " + ex.Message);
                    return McpToolError.Unavailable("The call was not made because it could not be recorded in the audit. Try again.");
                }
            }

            Stopwatch elapsed = Stopwatch.StartNew();
            try
            {
                object answer;
                using (AgentActScope.Push(act))
                {
                    answer = await call().ConfigureAwait(false);
                }

                Conclude(act, answer, operation);
                return answer;
            }
            catch (Exception ex)
            {
                act.Result = AgentActResultEnum.Failed;
                act.ErrorCode = ex is OperationCanceledException ? "Cancelled" : McpToolErrorCodeEnum.Failed.ToString();
                throw;
            }
            finally
            {
                act.DurationMs = elapsed.ElapsedMilliseconds;
                await StoreEndAsync(act).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// What one run did: the changes it made or began, oldest first, without its reads and without what was refused or
        /// only proposed. A turn that is resumed reads it to know what is already done.
        /// </summary>
        /// <param name="turnId">Turn (trn_), or null when a mission is given.</param>
        /// <param name="missionId">Mission (msn_), or null when a turn is given.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The acts, at most <see cref="MaxRunActs"/>.</returns>
        /// <exception cref="ArgumentException">Neither or both of the two are given.</exception>
        public async Task<List<AgentAct>> ReadMadeByRunAsync(string? turnId, string? missionId, CancellationToken token = default)
        {
            return await _Database.AgentActs.EnumerateMadeByRunAsync(turnId, missionId, MaxRunActs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read one act the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Act (aga_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The act, or null.</returns>
        /// <exception cref="ArgumentNullException">An argument is null or empty.</exception>
        public async Task<AgentAct?> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            return await _Database.AgentActs.ReadAsync(id, await ScopeAsync(caller, token).ConfigureAwait(false), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read one page of the acts the caller may see: everything for a global administrator, the tenant for its
        /// administrators, the acts done for them for other people, and an employee's own and its reports' acts for an employee.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public async Task<EnumerationResult<AgentAct>> EnumerateAsync(AuthContext caller, AgentActQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            AgentActScopeFilter scope = await ScopeAsync(caller, token).ConfigureAwait(false);
            if (query.IncludeReads) await FlushAsync(token).ConfigureAwait(false);
            return await _Database.AgentActs.EnumerateAsync(query, scope, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Every act the filters select and the caller may see, oldest first.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Filters. Its paging and order are not used.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The acts.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The filters select more than <see cref="MaxExportActs"/>.</exception>
        public async Task<List<AgentAct>> ExportAsync(AuthContext caller, AgentActQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            query.Skip = 0;
            query.ContinuationToken = null;
            query.MaxResults = 1000;
            query.Order = EnumerationOrderEnum.CreatedAscending;
            query.CreatedBefore ??= DateTime.UtcNow;
            List<AgentAct> acts = new List<AgentAct>();
            while (true)
            {
                EnumerationResult<AgentAct> page = await EnumerateAsync(caller, query, token).ConfigureAwait(false);
                if (page.TotalRecords > MaxExportActs)
                    throw new ArgumentException("The filters select " + page.TotalRecords + " acts and one export holds " + MaxExportActs + ". Narrow the time range.");
                acts.AddRange(page.Objects);
                if (String.IsNullOrEmpty(page.ContinuationToken) || page.Objects.Count == 0) return acts;
                query.ContinuationToken = page.ContinuationToken;
            }
        }

        /// <summary>
        /// Wait until every read queued before this call is written.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        public async Task FlushAsync(CancellationToken token = default)
        {
            AgentAuditQueueItem marker = new AgentAuditQueueItem { Written = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously) };
            try
            {
                await _Queue.Writer.WriteAsync(marker, token).ConfigureAwait(false);
            }
            catch (ChannelClosedException)
            {
                await _Writer.ConfigureAwait(false);
                return;
            }

            await marker.Written.Task.WaitAsync(token).ConfigureAwait(false);
        }

        /// <summary>
        /// Write what is queued and stop.
        /// </summary>
        public async ValueTask DisposeAsync()
        {
            _Queue.Writer.TryComplete();
            await _Writer.ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static void Conclude(AgentAct act, object answer, ResourceOperationEnum operation)
        {
            if (act.Decision != AgentActDecisionEnum.Allowed)
            {
                act.Result = AgentActResultEnum.NotPerformed;
                return;
            }

            if (answer is McpToolError error)
            {
                act.ErrorCode = error.Code ?? error.ErrorCode.ToString();
                bool refused = error.ErrorCode == McpToolErrorCodeEnum.Forbidden;
                act.Decision = refused ? AgentActDecisionEnum.Refused : AgentActDecisionEnum.Allowed;
                act.Result = refused ? AgentActResultEnum.NotPerformed : AgentActResultEnum.Failed;
                return;
            }

            act.Result = AgentActResultEnum.Succeeded;
            if (!act.ReadOnly && (operation == ResourceOperationEnum.Create || act.SubjectId == null))
                act.SubjectId = RecordIdReader.FromAnswer(TextOf(answer)) ?? act.SubjectId;
        }

        private static string? TextOf(object answer)
        {
            if (answer is string text) return text;
            try
            {
                return JsonSerializer.Serialize(answer);
            }
            catch (Exception ex) when (ex is NotSupportedException || ex is JsonException)
            {
                return null;
            }
        }

        private static string? Limit(string? text)
        {
            return text == null || text.Length <= AgentAct.MaxSummaryLength ? text : text.Substring(0, AgentAct.MaxSummaryLength);
        }

        private async Task StoreEndAsync(AgentAct act)
        {
            try
            {
                if (act.ReadOnly) await _Queue.Writer.WriteAsync(new AgentAuditQueueItem { Act = act }).ConfigureAwait(false);
                else await _Database.AgentActs.CompleteAsync(act).ConfigureAwait(false);
            }
            catch (ChannelClosedException)
            {
                await WriteBatchAsync(new List<AgentAct> { act }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "the end of " + act.Id + " was not recorded, so it reads Started: " + ex.Message);
            }
        }

        private async Task<AgentActScopeFilter> ScopeAsync(AuthContext caller, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!String.IsNullOrEmpty(caller.EmployeeId))
            {
                List<Employee> team = await _Database.Employees.EnumerateSubtreeAsync(caller.TenantId ?? String.Empty, caller.EmployeeId, token).ConfigureAwait(false);
                List<string> ids = team.Select(employee => employee.Id).ToList();
                if (!ids.Contains(caller.EmployeeId)) ids.Add(caller.EmployeeId);
                return new AgentActScopeFilter { TenantId = caller.TenantId ?? String.Empty, EmployeeIds = ids };
            }

            if (caller.IsAdmin) return new AgentActScopeFilter();
            if (caller.IsTenantAdmin) return new AgentActScopeFilter { TenantId = caller.TenantId ?? String.Empty };
            return new AgentActScopeFilter { TenantId = caller.TenantId ?? String.Empty, UserId = caller.UserId ?? String.Empty };
        }

        private async Task WriteQueueAsync()
        {
            List<AgentAct> batch = new List<AgentAct>(_BatchSize);
            List<TaskCompletionSource> waiting = new List<TaskCompletionSource>();
            while (await _Queue.Reader.WaitToReadAsync().ConfigureAwait(false))
            {
                while (batch.Count < _BatchSize && _Queue.Reader.TryRead(out AgentAuditQueueItem? item))
                {
                    if (item.Act != null) batch.Add(item.Act);
                    if (item.Written != null) waiting.Add(item.Written);
                }

                await WriteBatchAsync(batch).ConfigureAwait(false);
                batch.Clear();
                foreach (TaskCompletionSource written in waiting) written.TrySetResult();
                waiting.Clear();
            }
        }

        private async Task WriteBatchAsync(List<AgentAct> batch)
        {
            if (batch.Count == 0) return;
            try
            {
                await _Database.AgentActs.CreateAsync(batch).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + batch.Count + " read(s) were not recorded: " + ex.Message);
            }
        }

        #endregion
    }
}

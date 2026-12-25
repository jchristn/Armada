namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Scriptable captain turn runner for Ask Armada tests: records every options object, streams a chunk, optionally
    /// waits on a gate (to keep a turn running), and returns a configurable reply and tool calls.
    /// </summary>
    public sealed class StubAskTurnRunner : IAskCaptainTurnRunner
    {
        /// <summary>
        /// Options of every turn, in order.
        /// </summary>
        public List<CaptainChatTurnOptions> Calls { get; } = new List<CaptainChatTurnOptions>();

        /// <summary>
        /// Reply text returned by turns. Default "Done.".
        /// </summary>
        public string Reply { get; set; } = "Done.";

        /// <summary>
        /// Cost the harness reports at the end of a turn, or null for no metrics.
        /// </summary>
        public double? CostUsd { get; set; } = null;

        /// <summary>
        /// When set, the reply is a failure with this error.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// Error code sent with <see cref="Error"/>, or null.
        /// </summary>
        public Armada.Core.Enums.CaptainChatErrorCodeEnum? ErrorCode { get; set; } = null;

        /// <summary>
        /// When true, a turn with <see cref="Error"/> set returns as a turn that ran past its deadline: TimedOut set and
        /// metrics with a total time of 1,500 ms.
        /// </summary>
        public bool TimesOut { get; set; } = false;

        /// <summary>
        /// When set, every turn waits for this task before returning (or for cancellation).
        /// </summary>
        public TaskCompletionSource<bool>? Gate { get; set; } = null;

        /// <summary>
        /// When set, runs after the default chunk and tool event and before the gate, to stream more events mid-turn.
        /// </summary>
        public Action<CaptainChatTurnOptions>? BeforeGate { get; set; } = null;

        /// <summary>
        /// Tool calls returned by every turn.
        /// </summary>
        public List<ConversationToolCall> ToolCalls { get; set; } = new List<ConversationToolCall>();

        /// <summary>
        /// When true, a turn stopped while it waits at the gate returns a failed result, as a captain whose process the stop
        /// ended does when its exit is read before the cancellation, instead of throwing.
        /// </summary>
        public bool FailsWhenStopped { get; set; } = false;

        /// <inheritdoc />
        public async Task<CaptainChatTurnResult> RunTurnAsync(CaptainChatTurnOptions options, CancellationToken token = default)
        {
            lock (Calls) Calls.Add(options);
            options.OnChunk?.Invoke("partial ");
            options.OnTool?.Invoke(new CaptainToolActivity { Phase = "started", Id = "call_1", Name = "mcp__armada__status" });
            BeforeGate?.Invoke(options);
            TaskCompletionSource<bool>? gate = Gate;
            if (gate != null)
            {
                using (token.Register(() => gate.TrySetCanceled()))
                {
                    try
                    {
                        await gate.Task.ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (FailsWhenStopped)
                    {
                    }
                }
            }

            if (FailsWhenStopped && token.IsCancellationRequested)
                return new CaptainChatTurnResult { Response = new CaptainChatResponse { Success = false, Error = "The captain exited with code -1 before producing a response." } };
            token.ThrowIfCancellationRequested();
            CaptainChatTurnResult result = new CaptainChatTurnResult();
            result.Response = Error == null
                ? new CaptainChatResponse { Success = true, Reply = Reply, Model = "stub", Metrics = new CaptainChatMetrics { CostUsd = CostUsd } }
                : new CaptainChatResponse { Success = false, Error = Error, ErrorCode = ErrorCode };
            if (Error != null && TimesOut)
            {
                result.TimedOut = true;
                result.Response.Metrics = new CaptainChatMetrics { TotalMs = 1500 };
            }
            result.ToolCalls = new List<ConversationToolCall>();
            foreach (ConversationToolCall call in ToolCalls)
            {
                ConversationToolCall copy = new ConversationToolCall();
                copy.CallId = call.CallId;
                copy.ToolName = call.ToolName;
                copy.ArgumentsText = call.ArgumentsText;
                copy.ResultText = call.ResultText;
                copy.Ok = call.Ok;
                copy.PermissionDenied = call.PermissionDenied;
                result.ToolCalls.Add(copy);
            }

            return result;
        }
    }
}

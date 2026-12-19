namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Folds the started/completed tool-activity events of one captain turn into tool-call records, merged by call id.
    /// </summary>
    /// <remarks>Thread safety: all members lock an internal object; runtime output callbacks may arrive on any conversation.</remarks>
    public class ToolCallCollector
    {
        #region Public-Members

        /// <summary>
        /// Time source. Elapsed times are measured on its monotonic clock, never its wall clock, so a wall-clock jump
        /// (the host sleeping and waking, an NTP step) cannot inflate or negate them. Defaults to
        /// <see cref="TimeProvider.System"/>; tests substitute a provider whose wall clock jumps.
        /// </summary>
        internal TimeProvider Time
        {
            get => _Time;
            set => _Time = value ?? throw new ArgumentNullException(nameof(Time));
        }

        #endregion

        #region Private-Members

        private readonly object _Lock = new object();
        private readonly List<ConversationToolCall> _Calls = new List<ConversationToolCall>();
        private readonly Dictionary<string, ConversationToolCall> _ById = new Dictionary<string, ConversationToolCall>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> _Started = new Dictionary<string, long>(StringComparer.Ordinal);
        private TimeProvider _Time = TimeProvider.System;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Record a tool activity event.
        /// </summary>
        /// <param name="activity">Activity event; ignored when null.</param>
        public void Observe(CaptainToolActivity activity)
        {
            if (activity == null) return;
            // A call through call_read_tool or call_acting_tool is shown as the tool that ran.
            FoundToolCall? found = FoundToolCall.Read(activity.Name, activity.Arguments);
            if (found != null)
            {
                activity.Name = found.Name;
                activity.Arguments = found.ArgumentsJson;
            }

            lock (_Lock)
            {
                ConversationToolCall? call = null;
                if (!String.IsNullOrEmpty(activity.Id)) _ById.TryGetValue(activity.Id!, out call);
                bool seenBefore = call != null;

                if (call == null)
                {
                    call = new ConversationToolCall();
                    call.CallId = activity.Id;
                    _Calls.Add(call);
                    if (!String.IsNullOrEmpty(activity.Id))
                    {
                        _ById[activity.Id!] = call;
                        _Started[activity.Id!] = _Time.GetTimestamp();
                    }
                }

                if (FoundToolCall.IsCaller(activity.Name) && !String.IsNullOrEmpty(call.ToolName)) activity.Name = call.ToolName;
                if (!String.IsNullOrEmpty(activity.Name)) call.ToolName = activity.Name!;
                if (!String.IsNullOrEmpty(activity.Arguments)) call.ArgumentsText = activity.Arguments;
                if (activity.PermissionDenied == true)
                {
                    // A later typed report (Claude Code's permission_denials) marks a call already completed: keep its
                    // result text and timing.
                    call.PermissionDenied = true;
                    call.Ok = false;
                }
                else if (String.Equals(activity.Phase, "completed", StringComparison.OrdinalIgnoreCase))
                {
                    call.Ok = activity.Ok;
                    call.ResultText = activity.Result;
                    if (activity.ElapsedMs.HasValue)
                    {
                        // The runtime's own measurement (Mux elapsedMs, pi tool_execution_end durationMs).
                        call.ElapsedMs = (long)Math.Round(activity.ElapsedMs.Value);
                    }
                    else if (seenBefore && !call.ElapsedMs.HasValue && _Started.TryGetValue(activity.Id!, out long startedAt))
                    {
                        // The runtime reports no time of its own (Codex, OpenCode): the call took from when it was first
                        // seen starting until now, on the monotonic clock. A call first seen already completed has no
                        // start to measure from and keeps no time.
                        call.ElapsedMs = (long)Math.Round(_Time.GetElapsedTime(startedAt).TotalMilliseconds);
                    }
                }
            }
        }

        /// <summary>
        /// Tool name of a call seen earlier in the turn.
        /// </summary>
        /// <param name="callId">Call identifier.</param>
        /// <returns>The tool name, or null.</returns>
        public string? NameOf(string? callId)
        {
            if (String.IsNullOrEmpty(callId)) return null;
            lock (_Lock)
            {
                return _ById.TryGetValue(callId!, out ConversationToolCall? call) && !String.IsNullOrEmpty(call.ToolName) ? call.ToolName : null;
            }
        }

        /// <summary>
        /// Milliseconds since a call started.
        /// </summary>
        /// <param name="callId">Call identifier.</param>
        /// <returns>Elapsed milliseconds, or null when the call was not seen.</returns>
        public double? ElapsedSince(string? callId)
        {
            if (String.IsNullOrEmpty(callId)) return null;
            lock (_Lock)
            {
                return _Started.TryGetValue(callId!, out long started) ? _Time.GetElapsedTime(started).TotalMilliseconds : (double?)null;
            }
        }

        /// <summary>
        /// Snapshot of the collected calls in first-seen order.
        /// </summary>
        /// <returns>Tool calls.</returns>
        public List<ConversationToolCall> ToList()
        {
            lock (_Lock) return _Calls.Where(c => !String.IsNullOrEmpty(c.ToolName)).ToList();
        }

        #endregion
    }
}

namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Diagnostics;
    using System.IO;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using Armada.Server.WebSocket;

    /// <summary>
    /// Keeps a running agent process's liveness current: the per-process heartbeat loop, throttled heartbeat writes,
    /// reused process detection and the runtime observer. Split from AgentLifecycleHandler (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class AgentProcessLiveness
    {
        #region Private-Members

        private readonly string _Header = "[AgentProcessLiveness] ";
        private readonly AgentLifecycleHandler _Handler;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal AgentProcessLiveness(AgentLifecycleHandler admiral)
        {
            _Handler = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Start a periodic heartbeat loop for a tracked process so telemetry stays fresh
        /// even when the runtime is busy but not emitting output.
        /// </summary>
        internal void StartProcessLivenessHeartbeat(int processId, string captainId, string missionId)
        {
            CancellationTokenSource cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;
            if (!_Handler.ProcessHeartbeatLoops.TryAdd(processId, cts))
            {
                cts.Dispose();
                return;
            }

            TimeSpan interval = TimeSpan.FromSeconds(Math.Max(5, _Handler.Settings.HeartbeatIntervalSeconds));
            _ = Task.Run(async () =>
            {
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        await Task.Delay(interval, token).ConfigureAwait(false);
                        if (token.IsCancellationRequested) break;
                        if (!IsTrackedProcessAlive(processId)) break;

                        string? mappedCaptainId = null;
                        string? mappedMissionId = null;
                        lock (_Handler.ProcessToCaptain)
                        {
                            _Handler.ProcessToCaptain.TryGetValue(processId, out mappedCaptainId);
                            _Handler.ProcessToMission.TryGetValue(processId, out mappedMissionId);
                        }

                        if (!String.Equals(mappedCaptainId, captainId, StringComparison.Ordinal) ||
                            !String.Equals(mappedMissionId, missionId, StringComparison.Ordinal))
                        {
                            break;
                        }

                        // Refresh process-liveness telemetry ONLY. The output heartbeat
                        // (LastHeartbeatUtc, advanced by _Handler.HandleAgentHeartbeat on real agent output)
                        // must NOT be touched here: stall detection measures time since last output,
                        // so refreshing the heartbeat for a merely-alive process would mask a stalled
                        // agent that is running but producing nothing.
                        try { await _Handler.Database.Captains.UpdateProcessAliveAsync(captainId).ConfigureAwait(false); }
                        catch { }
                    }
                }
                catch (OperationCanceledException)
                {
                }
                finally
                {
                    if (_Handler.ProcessHeartbeatLoops.TryRemove(new KeyValuePair<int, CancellationTokenSource>(processId, cts)))
                    {
                        cts.Dispose();
                    }
                }
            });
        }

        /// <summary>
        /// Stop the periodic heartbeat loop for a tracked process.
        /// </summary>
        internal void StopProcessLivenessHeartbeat(int processId)
        {
            if (_Handler.ProcessHeartbeatLoops.TryRemove(processId, out CancellationTokenSource? cts))
            {
                try { cts.Cancel(); }
                catch { }
                cts.Dispose();
            }
        }

        /// <summary>
        /// Determine whether the tracked wrapper process is still alive.
        /// </summary>
        internal bool IsTrackedProcessAlive(int processId)
        {
            // A process launched here has its exact start time on record: a later process that reuses the id is not alive.
            if (_Handler.LocalLaunchStarts.TryGetValue(processId, out DateTime startedUtc))
                return ProcessSupervisor.IsTrackedProcessAlive(processId, null, processId, startedUtc);

            try
            {
                using Process process = Process.GetProcessById(processId);
                return !process.HasExited;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Whether a mission heartbeat should be written now: the first one for a mission, then at most one per
        /// persist interval. The interval is measured on the monotonic clock: on the wall clock a backward step
        /// suppressed writes until the clock caught up, and the mission looked stalled.
        /// </summary>
        /// <param name="missionId">Mission identifier.</param>
        /// <returns>True when the heartbeat should be persisted.</returns>
        internal bool ShouldPersistMissionHeartbeat(string missionId)
        {
            return ShouldPersistHeartbeat(_Handler.MissionHeartbeatWrites, missionId);
        }

        internal bool ShouldPersistHeartbeat(System.Collections.Concurrent.ConcurrentDictionary<string, long> writes, string key)
        {
            bool persist = false;
            long now = _Handler.Time.GetTimestamp();
            writes.AddOrUpdate(
                key,
                _ =>
                {
                    persist = true;
                    return now;
                },
                (_, previous) =>
                {
                    if (_Handler.Time.GetElapsedTime(previous, now) >= _Handler.MissionHeartbeatPersistInterval)
                    {
                        persist = true;
                        return now;
                    }

                    persist = false;
                    return previous;
                });
            return persist;
        }

        internal bool IsReusedLocalProcess(int processId, Mission? assignment)
        {
            int? recordedPid = null;
            DateTime? recordedStart = null;
            if (_Handler.LocalLaunchStarts.TryGetValue(processId, out DateTime memoryStart))
            {
                recordedPid = processId;
                recordedStart = memoryStart;
            }
            else if (assignment != null)
            {
                recordedPid = assignment.ProcessStartedPid;
                recordedStart = assignment.ProcessStartedUtc;
            }

            return ProcessSupervisor.CheckIdentity(processId, assignment?.StartedUtc, recordedPid, recordedStart) == ProcessIdentityEnum.Reused;
        }

        /// <summary>
        /// The one rule for an exit while a stop stands that nobody waits for: exit 0 is the agent's own end and completes the
        /// mission, any other code is the exit the stop was waiting for, and no crash.
        /// </summary>
        /// <param name="stopRequested">Whether a stop of the job stands.</param>
        /// <param name="exitCode">Exit code, or null when it is unknown.</param>
        /// <returns>True when the exit confirms the stop.</returns>
        internal static bool ConfirmsStop(bool stopRequested, int? exitCode)
        {
            return stopRequested && exitCode != 0;
        }

        internal void ObserveMissionRuntime(Armada.Runtimes.Interfaces.IAgentRuntime runtime, Captain captain, Mission mission,
            out ChatTurnTelemetryRecorder missionTelemetry, out LatestValueThrottle<RuntimeActivity> missionActivity)
        {
            if (runtime is RemoteAgentRuntime remote)
            {
                _Handler.RemoteMissionRuntimes[mission.Id] = remote;
                runtime.OnProcessExited += (_, _) => _Handler.RemoteMissionRuntimes.TryRemove(new KeyValuePair<string, RemoteAgentRuntime>(mission.Id, remote));
            }
            ChatTurnTelemetryRecorder telemetry = new ChatTurnTelemetryRecorder();
            AgentRuntimeEnum telemetryRuntime = captain.Runtime;
            _Handler.MissionTelemetry[mission.Id] = telemetry;
            if (runtime is IRawStdoutSource rawSource)
                rawSource.OnRawStdoutReceived += (processId, line) => telemetry.ObserveLine(telemetryRuntime, line);
            else
                runtime.OnStdoutReceived += (processId, line) => telemetry.ObserveLine(telemetryRuntime, line);

            // Raw CLI events are available locally and over Harbor; API lifecycle diagnostics travel on
            // general output forwarded by Harbor. Keep this separate from output heartbeats.
            Action<int, string> observeTool = (pid, line) =>
                _Handler.ToolWaits.GetOrAdd(pid, _ => new RuntimeToolWaitTracker()).Observe(captain.Runtime, line, DateTime.UtcNow);
            if (captain.Runtime == AgentRuntimeEnum.ApiEndpoint)
                runtime.OnOutputReceived += observeTool;
            else if (runtime is IRawStdoutSource toolSource)
                toolSource.OnRawStdoutReceived += observeTool;
            else
                runtime.OnStdoutReceived += observeTool;
            runtime.OnProcessExited += (pid, exitCode) => _Handler.ToolWaits.TryRemove(pid, out _);

            runtime.OnOutputReceived += _Handler.HandleAgentOutput;
            runtime.OnOutputReceived += _Handler.HandleAgentHeartbeat;
            runtime.OnStdoutReceived += _Handler.HandleAgentStdout;
            runtime.OnProviderError += _Handler.HandleAgentProviderError;
            runtime.OnActivity += _Handler.HandleAgentActivity;
            LatestValueThrottle<RuntimeActivity> activityBroadcast = _Handler.BeginMissionActivity(mission);
            runtime.OnProcessExited += (processId, exitCode) =>
            {
                if (runtime is RemoteAgentRuntime stopped)
                {
                    bool claimed = stopped.ExitClaimedByStop;
                    if (claimed || ConfirmsStop(stopped.StopRequested, exitCode))
                    {
                        _Handler.ForgetStoppedProcess(processId, !claimed);
                        return;
                    }
                }
                _Handler.HandleAgentProcessExited(processId, exitCode);
            };
            string exitedMissionId = mission.Id;
            runtime.OnProcessExited += (exitedPid, exitCode) => _Handler.EndMissionActivity(exitedMissionId, activityBroadcast);
            runtime.OnProcessExited += (exitedPid, exitCode) =>
            {
                CliPermissionService? permissions = _Handler.CliPermissions;
                if (permissions == null) return;
                _ = Task.Run(async () =>
                {
                    try { await permissions.CancelPendingAsync(null, exitedMissionId).ConfigureAwait(false); }
                    catch (Exception ex) { _Handler.Logging.Debug(_Header + "could not cancel CLI permission requests of " + exitedMissionId + ": " + ex.Message); }
                });
            };

            missionTelemetry = telemetry;
            missionActivity = activityBroadcast;
        }

        /// <summary>
        /// Store one captain-reported papercut as an event. Never throws into the output path: a
        /// malformed complaint must not disturb the mission that reported it.
        /// </summary>
        /// <param name="captainId">Reporting captain identifier.</param>
        /// <param name="missionId">Mission identifier, when the process is mapped to one.</param>
        /// <param name="value">Marker value that followed [ARMADA:PAPERCUT].</param>
        internal void HandlePapercutSignal(string captainId, string? missionId, string value)
        {
            Papercut? parsed = PapercutParser.TryParseValue(value);
            if (parsed == null)
            {
                _Handler.Logging.Debug(_Header + "unparseable papercut from captain " + captainId);
                return;
            }

            string capturedCaptainId = captainId;
            string? capturedMissionId = missionId;

            _ = Task.Run(async () =>
            {
                try
                {
                    string? targetMissionId = capturedMissionId;
                    if (String.IsNullOrEmpty(targetMissionId))
                    {
                        Captain? owner = await _Handler.Database.Captains.ReadAsync(capturedCaptainId).ConfigureAwait(false);
                        targetMissionId = owner?.ActiveMissionIds.Count == 1 ? owner.ActiveMissionIds[0] : null;
                    }

                    Mission? mission = null;
                    if (!String.IsNullOrEmpty(targetMissionId))
                    {
                        mission = await _Handler.Database.Missions.ReadAsync(targetMissionId!).ConfigureAwait(false);
                    }

                    // A judge reviews the work under review and already has a verdict channel for what
                    // it finds there. Letting it file papercuts as well splits review feedback across two
                    // surfaces, and the operator reads only one of them.
                    if (mission != null && DutyResolver.Of(mission) == DutyEnum.Judge)
                    {
                        _Handler.Logging.Debug(_Header + "ignoring papercut from judge mission " + mission.Id);
                        return;
                    }

                    if (!String.IsNullOrEmpty(targetMissionId))
                    {
                        int stored = _Handler.MissionPapercutCounts.AddOrUpdate(targetMissionId!, 1, (_, existing) => existing + 1);
                        if (stored > AgentLifecycleHandler.MaxPapercutsPerMission)
                        {
                            if (stored == AgentLifecycleHandler.MaxPapercutsPerMission + 1)
                            {
                                _Handler.Logging.Info(_Header + "mission " + targetMissionId +
                                    " reached the papercut cap of " + AgentLifecycleHandler.MaxPapercutsPerMission + "; later reports are dropped");
                            }

                            return;
                        }
                    }

                    Captain? captain = await _Handler.Database.Captains.ReadAsync(capturedCaptainId).ConfigureAwait(false);

                    parsed.CaptainId = capturedCaptainId;
                    parsed.MissionId = targetMissionId;
                    parsed.VesselId = mission?.VesselId;
                    parsed.VoyageId = mission?.VoyageId;
                    parsed.EmployeeName = mission?.EmployeeName;
                    parsed.Runtime = captain?.Runtime.ToString();
                    parsed.ReportedUtc = DateTime.UtcNow;

                    ArmadaEvent papercutEvent = PapercutService.ToEvent(parsed);
                    papercutEvent.TenantId = mission?.TenantId ?? captain?.TenantId;
                    papercutEvent.UserId = mission?.UserId ?? captain?.UserId;
                    await _Handler.Database.Events.CreateAsync(papercutEvent).ConfigureAwait(false);

                    _Handler.Logging.Debug(_Header + "papercut from captain " + capturedCaptainId + " [" +
                        parsed.Category + "/" + parsed.Severity + "] " + parsed.Title);
                }
                catch (Exception ex)
                {
                    _Handler.Logging.Warn(_Header + "error storing papercut: " + ex.ToString());
                }
            });
        }

        #endregion
    }
}

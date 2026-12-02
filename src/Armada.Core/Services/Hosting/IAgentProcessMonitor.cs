namespace Armada.Core.Services.Hosting
{
    using System;

    /// <summary>
    /// What the Admiral's health check asks the process host about a running agent process (R17-3.1). The host runs the
    /// agents (the Admiral server's lifecycle handler and its Harbor connections); the health check only asks. Every
    /// member must be fast and must not block. Thread safety: implementations must be safe to call from any thread.
    /// </summary>
    public interface IAgentProcessMonitor
    {
        /// <summary>
        /// Whether the process was launched by this Admiral and is still running under its runtime's exit callback. Such a
        /// process is owned by that callback: the health check and the orphan sweep treat it as alive instead of probing
        /// the operating system, which cannot see in-process captains or Harbor-hosted ones.
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <returns>True when tracked.</returns>
        bool IsProcessTracked(int processId);

        /// <summary>
        /// Whether the process's exit was received and is being handled by the exit callback, so the health check must
        /// not start recovery for it.
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <returns>True while the exit is being handled.</returns>
        bool IsProcessExitHandled(int processId);

        /// <summary>
        /// Whether the process is owned by a Harbor and can outlive this Admiral.
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <returns>True for a Harbor-owned process.</returns>
        bool IsRemoteProcessTracked(int processId);

        /// <summary>
        /// Whether a process restored from a Harbor is still within its bounded startup wait to report its status.
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <returns>True while waiting for the Harbor to reconnect.</returns>
        bool IsProcessAwaitingReconnect(int processId);

        /// <summary>
        /// Start of the oldest outstanding runtime tool call of the process, or null. Does not refresh output heartbeats.
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <returns>The start time, or null when no tool call is outstanding.</returns>
        DateTime? GetToolWaitStartedUtc(int processId);
    }
}

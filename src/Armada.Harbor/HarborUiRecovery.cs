namespace Armada.Harbor
{
    using System;
    using System.Diagnostics;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;

    /// <summary>
    /// Brings the desktop UI back to a Harbor that fell back to running headless because no display was active (a Mac
    /// started or restarted while locked with its display asleep). Once a display has been active for two checks in a
    /// row and no job is running, it starts a fresh Harbor with the same arguments and asks this one to stop; the
    /// relaunched copy waits for this process to exit first, because the app allows one copy. The UI cannot be started
    /// again in the same process. macOS only. Thread safety: start once.
    /// </summary>
    public class HarborUiRecovery
    {
        #region Public-Members

        /// <summary>
        /// How often the display and the running jobs are checked.
        /// </summary>
        public static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(30);

        #endregion

        #region Private-Members

        private const string _Header = "[Harbor] ";
        private readonly LoggingModule _Logging;
        private readonly HarborLinkHost _Host;
        private readonly string[] _Args;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="host">The headless link host, whose running jobs block a relaunch.</param>
        /// <param name="args">The arguments Harbor was started with, passed to the relaunched copy.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public HarborUiRecovery(LoggingModule logging, HarborLinkHost host, string[] args)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Host = host ?? throw new ArgumentNullException(nameof(host));
            _Args = args ?? throw new ArgumentNullException(nameof(args));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// True when a UI that failed to start is worth retrying: on macOS with no active display now. A failure with a
        /// display active would fail again, so it is not retried.
        /// </summary>
        /// <returns>True to watch for a display.</returns>
        public static bool ShouldWatch()
        {
            int? displays = MacDisplayProbe.ActiveDisplayCount();
            return displays.HasValue && displays.Value == 0;
        }

        /// <summary>
        /// Check until a display is active and no job runs, relaunch Harbor, and cancel <paramref name="stop"/> so this
        /// copy exits. Returns when it relaunched or <paramref name="token"/> was cancelled.
        /// </summary>
        /// <param name="stop">Cancelled to stop this headless Harbor once the relaunch has started.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">stop is null.</exception>
        public async Task WatchAsync(CancellationTokenSource stop, CancellationToken token = default)
        {
            if (stop == null) throw new ArgumentNullException(nameof(stop));
            _Logging.Info(_Header + "no display is active; the window will come back once one is and no job is running");

            int activeChecks = 0;
            bool waitingOnJobsLogged = false;
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(CheckInterval, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                int? displays = MacDisplayProbe.ActiveDisplayCount();
                if (!displays.HasValue || displays.Value == 0)
                {
                    activeChecks = 0;
                    continue;
                }

                // A display just waking can go back to sleep; wait for a second check in a row.
                activeChecks++;
                if (activeChecks < 2) continue;

                int jobs = _Host.JobState.LiveJobIds().Count;
                if (jobs > 0)
                {
                    if (!waitingOnJobsLogged) _Logging.Info(_Header + "a display is active; the window will come back when " + jobs + " running job(s) finish");
                    waitingOnJobsLogged = true;
                    continue;
                }

                if (Relaunch())
                {
                    stop.Cancel();
                    return;
                }

                // The relaunch could not start; stay headless and keep serving work.
                return;
            }
        }

        #endregion

        #region Private-Methods

        private bool Relaunch()
        {
            try
            {
                string? executable = Environment.ProcessPath;
                if (String.IsNullOrEmpty(executable))
                {
                    _Logging.Warn(_Header + "cannot bring the window back: this process's path is unknown");
                    return false;
                }

                // Wait for this copy to exit, then start Harbor again: through LaunchServices from an app bundle (so it
                // runs as the app, with its Dock and menu-bar behavior), or the executable itself otherwise.
                int bundleEnd = executable.IndexOf(".app/Contents/MacOS/", StringComparison.Ordinal);
                string start = bundleEnd >= 0
                    ? "exec /usr/bin/open -a \"$target\" --args \"$@\""
                    : "exec \"$target\" \"$@\" >/dev/null 2>&1";
                string target = bundleEnd >= 0 ? executable.Substring(0, bundleEnd + 4) : executable;

                ProcessStartInfo psi = new ProcessStartInfo("/bin/sh") { UseShellExecute = false };
                psi.ArgumentList.Add("-c");
                psi.ArgumentList.Add("pid=\"$1\"; target=\"$2\"; shift 2; while kill -0 \"$pid\" 2>/dev/null; do sleep 0.5; done; " + start);
                psi.ArgumentList.Add("harbor-relaunch");
                psi.ArgumentList.Add(Environment.ProcessId.ToString());
                psi.ArgumentList.Add(target);
                foreach (string arg in _Args) psi.ArgumentList.Add(arg);

                using (Process? process = Process.Start(psi))
                {
                    if (process == null)
                    {
                        _Logging.Warn(_Header + "cannot bring the window back: the relaunch did not start");
                        return false;
                    }
                }

                _Logging.Info(_Header + "a display is active and no job is running; restarting Harbor to bring its window back");
                return true;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "cannot bring the window back: " + ex.Message);
                return false;
            }
        }

        #endregion
    }
}

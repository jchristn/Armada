namespace Armada.Harbor
{
    using System;
    using System.Runtime.InteropServices;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using SyslogLogging;

    /// <summary>
    /// Runs Harbor's link to the Admiral without a window or tray icon: for <c>--headless</c>, and as the fallback when
    /// the desktop UI cannot start (for example a Mac whose display is asleep fails Avalonia's render timer with -6661).
    /// Work keeps flowing to this computer either way. After a fallback on a Mac with no active display, Harbor restarts
    /// itself with its window once a display is active and no job is running (<see cref="HarborUiRecovery"/>).
    /// </summary>
    public static class HarborHeadlessRunner
    {
        /// <summary>
        /// Command-line flag that starts Harbor headless.
        /// </summary>
        public const string HeadlessFlag = "--headless";

        /// <summary>
        /// Load the settings and keep the link up until SIGTERM, SIGINT or Ctrl-C.
        /// </summary>
        /// <param name="reason">Why Harbor is running headless, for the log.</param>
        /// <param name="relaunchArgs">The arguments Harbor was started with, when the desktop UI failed and should be tried
        /// again once a display is active; null for a requested headless run.</param>
        /// <returns>Process exit code.</returns>
        public static int Run(string reason, string[]? relaunchArgs = null)
        {
            HarborAppSettings settings = HarborAppSettings.Load();
            LoggingModule logging = MainWindow.CreateLogging();
            logging.Info("[Harbor] running headless: " + reason);

            HarborStopRecord? previous = HarborStopRecord.Take(HarborAppSettings.SettingsDirectory(), logging);
            if (previous != null) logging.Info("[Harbor] the last headless run was stopped by " + previous.Reason + " at " + previous.StoppedUtc.ToString("u") + " with " + previous.Jobs.Count + " running job(s)");

            using CancellationTokenSource stop = new CancellationTokenSource();
            HarborJobState jobs = new HarborJobState();
            Console.CancelKeyPress += (sender, args) => { args.Cancel = true; Stop("Ctrl-C", jobs, logging, HarborAppSettings.SettingsDirectory(), stop); };
            using PosixSignalRegistration term = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context => { context.Cancel = true; Stop("SIGTERM", jobs, logging, HarborAppSettings.SettingsDirectory(), stop); });

            HarborLinkHost host = new HarborLinkHost(settings, logging, jobs);
            host.OnLinkState = state => logging.Info("[Harbor] link " + state);
            host.OnDetail = detail => logging.Info("[Harbor] " + detail);

            if (relaunchArgs != null && HarborUiRecovery.ShouldWatch())
            {
                HarborUiRecovery recovery = new HarborUiRecovery(logging, host, relaunchArgs);
                _ = Task.Run(() => recovery.WatchAsync(stop, stop.Token));
            }

            try
            {
                host.RunAsync(stop.Token).GetAwaiter().GetResult();
            }
            catch (OperationCanceledException)
            {
            }

            logging.Info("[Harbor] headless run stopped");
            return 0;
        }

        /// <summary>
        /// Answer a stop signal: log it with the number of running jobs, store the <see cref="HarborStopRecord"/>, and end
        /// the link. The jobs are read and stored before the link closes. A second signal does nothing.
        /// </summary>
        /// <param name="reason">The signal, for example SIGTERM.</param>
        /// <param name="jobs">What Harbor knows about its jobs.</param>
        /// <param name="logging">Harbor log.</param>
        /// <param name="directory">The Harbor settings folder, where the record is stored.</param>
        /// <param name="stop">Cancelled to end the link, also when the record could not be stored.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static void Stop(string reason, HarborJobState jobs, LoggingModule logging, string directory, CancellationTokenSource stop)
        {
            if (reason == null) throw new ArgumentNullException(nameof(reason));
            if (jobs == null) throw new ArgumentNullException(nameof(jobs));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            if (directory == null) throw new ArgumentNullException(nameof(directory));
            if (stop == null) throw new ArgumentNullException(nameof(stop));
            if (stop.IsCancellationRequested) return;

            try
            {
                HarborStopRecord record = HarborStopRecord.Create(reason, jobs.LiveJobs(), DateTime.UtcNow);
                logging.Info("[Harbor] stopping on " + reason + " with " + record.Jobs.Count + " running job(s)");
                record.Save(directory, logging);
            }
            finally
            {
                stop.Cancel();
            }
        }
    }
}

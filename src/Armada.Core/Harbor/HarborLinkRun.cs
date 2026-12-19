namespace Armada.Core.Harbor
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Runs the link to the Admiral for a window that does not await it, so a link that cannot start is reported
    /// instead of showing Connecting for good.
    /// </summary>
    public static class HarborLinkRun
    {
        /// <summary>
        /// Run the link until it ends. Continues on the caller's context, so the report may touch the window.
        /// </summary>
        /// <param name="run">Runs the link.</param>
        /// <param name="failed">Told why the link could not run. Not called after a disconnect.</param>
        /// <param name="token">Cancelled to disconnect.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when run or failed is null.</exception>
        public static async Task RunAsync(Func<CancellationToken, Task> run, Action<Exception> failed, CancellationToken token)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (failed == null) throw new ArgumentNullException(nameof(failed));
            try
            {
                await run(token).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested) failed(ex);
            }
        }
    }
}

namespace Armada.Server
{
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// Shows what happened one thing after the other, in the order it was told, without making the teller wait. An event that
    /// takes longer to read is not overtaken by the next one.
    /// </summary>
    internal sealed class ChatFeedOrder
    {
        private readonly object _Lock = new object();
        private readonly Action<string, Exception> _OnFailed;
        private Task _Last = Task.CompletedTask;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="onFailed">Told what could not be shown, and why.</param>
        /// <exception cref="ArgumentNullException">Thrown when onFailed is null.</exception>
        internal ChatFeedOrder(Action<string, Exception> onFailed)
        {
            _OnFailed = onFailed ?? throw new ArgumentNullException(nameof(onFailed));
        }

        /// <summary>
        /// Show something after everything that was added before it. It runs in the context of the caller.
        /// </summary>
        /// <param name="what">Its name, for the log.</param>
        /// <param name="show">Shows it.</param>
        /// <returns>Completes when it was shown or failed. It never throws.</returns>
        /// <exception cref="ArgumentNullException">Thrown when show is null.</exception>
        internal Task Add(string what, Func<Task<int>> show)
        {
            ArgumentNullException.ThrowIfNull(show);
            lock (_Lock)
            {
                _Last = _Last.ContinueWith(_ => ShowAsync(what, show), TaskScheduler.Default).Unwrap();
                return _Last;
            }
        }

        private async Task ShowAsync(string what, Func<Task<int>> show)
        {
            try
            {
                await show().ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // The Admiral stops.
            }
            catch (Exception ex)
            {
                _OnFailed(what, ex);
            }
        }
    }
}

namespace Armada.Core.Services.Releases
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// A command that runs in a directory of a release on a Harbor.
    /// </summary>
    internal sealed class HarborReleaseWork
    {
        private static readonly TimeSpan _Wait = TimeSpan.FromSeconds(30);
        private readonly CancellationTokenSource _Stop;
        private readonly TaskCompletionSource _Ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        internal HarborReleaseWork(bool push, CancellationToken token)
        {
            Push = push;
            _Stop = CancellationTokenSource.CreateLinkedTokenSource(token);
            Token = _Stop.Token;
        }

        internal bool Push { get; }

        internal CancellationToken Token { get; }

        internal async Task StopAsync()
        {
            try { await _Stop.CancelAsync().ConfigureAwait(false); }
            catch (ObjectDisposedException) { }
            try { await _Ended.Task.WaitAsync(_Wait).ConfigureAwait(false); }
            catch (TimeoutException ex) { throw new InvalidOperationException("A command of the release did not stop.", ex); }
        }

        internal void Ended()
        {
            _Ended.TrySetResult();
            _Stop.Dispose();
        }
    }
}

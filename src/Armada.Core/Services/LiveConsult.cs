namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// A consult whose turn runs in this process. Its asker stops waiting or its turn ends first, and exactly one of the two
    /// decides whether the answer goes back in the call or as a ticket.
    /// </summary>
    internal sealed class LiveConsult
    {
        private readonly object _Lock = new object();
        private readonly CancellationTokenSource _Stop = new CancellationTokenSource();
        private bool _Finished = false;
        private bool _Ticketed = false;

        internal LiveConsult(Consult consult, string answererName)
        {
            Consult = consult ?? throw new ArgumentNullException(nameof(consult));
            AnswererName = answererName;
        }

        internal Consult Consult { get; }

        internal string AnswererName { get; }

        internal Task Work { get; set; } = Task.CompletedTask;

        internal CancellationToken Stopped => _Stop.Token;

        internal string? StopReason { get; private set; } = null;

        internal Task StopAsync(string reason)
        {
            StopReason ??= reason;
            return _Stop.CancelAsync();
        }

        /// <summary>
        /// The asker stops waiting. True when the answer has to come as a ticket.
        /// </summary>
        internal bool StopWaiting()
        {
            lock (_Lock)
            {
                if (!_Finished) _Ticketed = true;
                return _Ticketed;
            }
        }

        /// <summary>
        /// The turn ended. True when the asker no longer waits.
        /// </summary>
        internal bool Finish()
        {
            lock (_Lock)
            {
                _Finished = true;
                return _Ticketed;
            }
        }
    }
}

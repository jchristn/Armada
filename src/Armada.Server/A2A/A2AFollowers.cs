namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The task records an A2A handler is following now, and a wake-up for each when its record changes. A record nobody
    /// follows is brought up to date by <see cref="A2AResumer"/>. Thread safe.
    /// </summary>
    internal sealed class A2AFollowers
    {
        private static readonly TimeSpan _ExpectFor = TimeSpan.FromSeconds(30);
        private readonly ConcurrentDictionary<string, Follower> _Following = new ConcurrentDictionary<string, Follower>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, Expected> _Expected = new ConcurrentDictionary<string, Expected>(StringComparer.Ordinal);

        // True while a handler follows the record, or Voltaic has not yet saved the state a handler announced last.
        internal bool IsFollowing(string taskId)
        {
            if (_Following.ContainsKey(taskId)) return true;
            if (!_Expected.TryGetValue(taskId, out Expected? expected)) return false;
            if (DateTime.UtcNow - expected.SinceUtc < _ExpectFor) return true;
            _Expected.TryRemove(new System.Collections.Generic.KeyValuePair<string, Expected>(taskId, expected));
            return false;
        }

        // A handler announces a state; the queue applies it later, after the handler may have returned.
        internal void Expect(string taskId, Armada.Core.Enums.AgentTaskStateEnum state)
        {
            _Expected[taskId] = new Expected(state);
        }

        // Voltaic saved a state of the task.
        internal void Saved(string taskId, Armada.Core.Enums.AgentTaskStateEnum state)
        {
            if (_Expected.TryGetValue(taskId, out Expected? expected) && expected.State == state)
                _Expected.TryRemove(new System.Collections.Generic.KeyValuePair<string, Expected>(taskId, expected));
        }

        // Start following a task record. Dispose the result when done.
        internal Follower Follow(string taskId)
        {
            Follower follower = new Follower(this, taskId);
            _Following[taskId] = follower;
            return follower;
        }

        internal void OnChanged(object? sender, AgentTaskChange change)
        {
            if (change != null && _Following.TryGetValue(change.Id, out Follower? follower)) follower.Signal();
        }

        private void Remove(Follower follower)
        {
            _Following.TryRemove(new System.Collections.Generic.KeyValuePair<string, Follower>(follower.TaskId, follower));
        }

        private sealed class Expected
        {
            internal Expected(Armada.Core.Enums.AgentTaskStateEnum state)
            {
                State = state;
            }

            internal Armada.Core.Enums.AgentTaskStateEnum State { get; }

            internal DateTime SinceUtc { get; } = DateTime.UtcNow;
        }

        internal sealed class Follower : IDisposable
        {
            private readonly A2AFollowers _Owner;
            private readonly SemaphoreSlim _Changed = new SemaphoreSlim(0, 1);

            internal Follower(A2AFollowers owner, string taskId)
            {
                _Owner = owner;
                TaskId = taskId;
            }

            internal string TaskId { get; }

            internal void Signal()
            {
                try
                {
                    if (_Changed.CurrentCount == 0) _Changed.Release();
                }
                catch (SemaphoreFullException)
                {
                }
                catch (ObjectDisposedException)
                {
                }
            }

            // Wait for a change of the record, at most the given time.
            internal async Task WaitAsync(TimeSpan most, CancellationToken token)
            {
                try
                {
                    await _Changed.WaitAsync(most, token).ConfigureAwait(false);
                }
                catch (ObjectDisposedException)
                {
                }
            }

            public void Dispose()
            {
                _Owner.Remove(this);
                _Changed.Dispose();
            }
        }
    }
}

namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// A git command could not take its clone's <see cref="SharedCloneLock"/> in time because other commands on the same
    /// clone held it.
    /// </summary>
    public sealed class SharedCloneLockTimeoutException : TimeoutException
    {
        /// <summary>
        /// Normalized path of the clone whose lock was busy.
        /// </summary>
        public string ClonePath { get; }

        /// <summary>
        /// The command that was waiting.
        /// </summary>
        public string Operation { get; }

        /// <summary>
        /// How long it waited.
        /// </summary>
        public TimeSpan Waited { get; }

        /// <summary>
        /// Describe the busy lock.
        /// </summary>
        /// <param name="clonePath">Normalized path of the clone.</param>
        /// <param name="operation">The command that was waiting.</param>
        /// <param name="waited">How long it waited.</param>
        public SharedCloneLockTimeoutException(string clonePath, string operation, TimeSpan waited)
            : base("Waited " + (int)waited.TotalSeconds + " s for the shared clone " + clonePath
                + " to be free before running " + (String.IsNullOrEmpty(operation) ? "a git command" : operation)
                + "; other fetches, pushes or ref updates on the same clone held it the whole time. "
                + "Check for a hung git process on this clone, or raise SharedCloneLock.WaitTimeout.")
        {
            ClonePath = clonePath ?? String.Empty;
            Operation = operation ?? String.Empty;
            Waited = waited;
        }
    }
}

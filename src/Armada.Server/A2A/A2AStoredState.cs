namespace Armada.Server.A2A
{
    using System;

    /// <summary>
    /// What a task binding keeps of the protocol's view besides its state: the task's metadata and the message of its last
    /// status, each as A2A JSON.
    /// </summary>
    internal sealed class A2AStoredState
    {
        public string? TaskMetadataJson { get; set; } = null;

        public string? StatusMessageJson { get; set; } = null;

        public DateTimeOffset? StatusTimestamp { get; set; } = null;
    }
}

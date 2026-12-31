namespace Armada.Server
{
    /// <summary>
    /// How far one agent launch got, so its failure can say whether an agent may have started.
    /// </summary>
    internal sealed class LaunchProgress
    {
        /// <summary>
        /// Whether an agent may have started. False until the runtime reports a process, or a Harbor was asked for one and did
        /// not answer that it could not start it.
        /// </summary>
        internal volatile bool MayHaveStarted = false;
    }
}

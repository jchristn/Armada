namespace Armada.Runtimes
{
    using System;

    /// <summary>
    /// Where a test host refuses to launch a real agent CLI. Nothing is set in a product process, so nothing is refused there.
    /// </summary>
    internal static class HarnessLaunchGuard
    {
        /// <summary>
        /// Told the command of each launch before it starts. It throws to refuse.
        /// </summary>
        internal static Action<string>? BeforeLaunch { get; set; } = null;

        /// <summary>
        /// Ask whether a command may be launched.
        /// </summary>
        /// <param name="command">Command name or path.</param>
        internal static void Check(string command)
        {
            BeforeLaunch?.Invoke(command);
        }
    }
}

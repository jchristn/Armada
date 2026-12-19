namespace Armada.Core.Services.Hosting
{
    using System;

    /// <summary>
    /// Ends a program that failed when it is process 1, as it is in a container. The .NET runtime ends a failed program with
    /// a signal that Linux does not deliver to process 1: without this the process stays, uses a whole processor and answers
    /// nothing, and no restart policy sees it.
    /// </summary>
    public static class InitProcessExit
    {
        /// <summary>
        /// Exit status after an unhandled exception: the one a shell shows for the runtime's own abort.
        /// </summary>
        public const int ExitCode = 134;

        /// <summary>
        /// Exit now when the program is ending and is process 1. Call it last in an unhandled exception handler.
        /// </summary>
        /// <param name="isTerminating">Whether the runtime is ending the program.</param>
        public static void ExitIfNeeded(bool isTerminating)
        {
            if (IsNeeded(isTerminating, Environment.ProcessId)) Environment.Exit(ExitCode);
        }

        /// <summary>
        /// Whether the program must end itself.
        /// </summary>
        /// <param name="isTerminating">Whether the runtime is ending the program.</param>
        /// <param name="processId">Process id of the program.</param>
        /// <returns>True for a failing process 1.</returns>
        internal static bool IsNeeded(bool isTerminating, int processId)
        {
            return isTerminating && processId == 1;
        }
    }
}

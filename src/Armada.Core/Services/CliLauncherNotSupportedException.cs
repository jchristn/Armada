namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Raised when a CLI resolves to a Windows batch file that is not an npm shim. Armada never passes captain arguments
    /// through cmd.exe, so such a launcher is refused; point the captain at the CLI's .exe or JavaScript entry point.
    /// </summary>
    public class CliLauncherNotSupportedException : InvalidOperationException
    {
        #region Public-Members

        /// <summary>
        /// The batch file that was refused.
        /// </summary>
        public string LauncherPath { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="launcherPath">The batch file that was refused.</param>
        /// <param name="reason">Why it was refused.</param>
        public CliLauncherNotSupportedException(string launcherPath, string reason)
            : base(String.IsNullOrWhiteSpace(reason) ? "The CLI launcher is not supported." : reason)
        {
            LauncherPath = launcherPath ?? String.Empty;
        }

        #endregion
    }
}

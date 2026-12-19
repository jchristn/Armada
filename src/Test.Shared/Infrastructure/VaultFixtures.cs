namespace Test.Shared.Infrastructure
{
    using System;
    using System.IO;
    using System.Threading.Tasks;
    using Armada.Core.Security;
    using SyslogLogging;

    /// <summary>
    /// What the vault suites share: key files in temporary directories and stub programs. Nothing here touches the operating
    /// system's credential store or a real secret manager.
    /// </summary>
    public static class VaultFixtures
    {
        /// <summary>
        /// A master key in a new temporary directory.
        /// </summary>
        /// <param name="file">The key file.</param>
        /// <returns>The provider.</returns>
        public static MasterKeyProvider NewKeys(out string file)
        {
            file = Path.Combine(TestTemp.NewDirectory("vault-key"), "master.key");
            return new MasterKeyProvider(null, "vault", file);
        }

        /// <summary>
        /// Logging that writes to a file, so that a test can look for a value in it.
        /// </summary>
        /// <param name="file">The log file.</param>
        /// <returns>Logging.</returns>
        public static LoggingModule Logging(out string file)
        {
            file = Path.Combine(TestTemp.NewDirectory("vault-log"), "log.txt");
            LoggingModule logging = new LoggingModule(file, FileLoggingMode.SingleLogFile, false);
            logging.Settings.EnableConsole = false;
            return logging;
        }

        /// <summary>
        /// Write a stub program: a shell script that a provider runs in place of a vendor's tool.
        /// </summary>
        /// <param name="directory">Directory.</param>
        /// <param name="name">File name.</param>
        /// <param name="body">Script after the first line.</param>
        /// <returns>Its path.</returns>
        public static async Task<string> ProgramAsync(string directory, string name, string body)
        {
            string path = Path.Combine(directory, name);
            await File.WriteAllTextAsync(path, "#!/bin/sh\n" + body + "\n").ConfigureAwait(false);
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            return path;
        }
    }
}

namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    /// <summary>
    /// Keeps the tests from running the real GitHub CLI, which acts on the account of whoever runs them. It changes the PATH of
    /// the test process, which every process it starts inherits. A case that needs gh puts its own shim in place.
    /// </summary>
    public static class RealGhGuard
    {
        /// <summary>
        /// What the stand-in for gh says when something runs it.
        /// </summary>
        public const string Refusal = "A test was about to run the real gh, which is refused. Point the case at a shim (GitService.GhExecutable).";

        /// <summary>
        /// Take the real gh out of reach of this process and those it starts. Windows finds only gh.exe by its bare name, so a
        /// script cannot stand in front of it there; the folders that hold it leave the PATH instead.
        /// </summary>
        public static void Arm()
        {
            string? path = Environment.GetEnvironmentVariable("PATH");
            if (OperatingSystem.IsWindows())
            {
                Environment.SetEnvironmentVariable("PATH", Without(path, ';', folder => File.Exists(Path.Combine(folder, "gh.exe"))));
                return;
            }

            string directory = TestTemp.NewDirectory("no-gh");
            string script = Path.Combine(directory, "gh");
            File.WriteAllText(script, "#!/bin/sh\necho '" + Refusal + "' >&2\nexit 97\n");
            File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            Environment.SetEnvironmentVariable("PATH", String.IsNullOrEmpty(path) ? directory : directory + ":" + path);
        }

        /// <summary>
        /// A PATH without the folders that hold a program.
        /// </summary>
        /// <param name="path">PATH, or null.</param>
        /// <param name="separator">What stands between its folders.</param>
        /// <param name="holds">Whether a folder holds the program.</param>
        /// <returns>The other folders, in their order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when holds is null.</exception>
        public static string Without(string? path, char separator, Func<string, bool> holds)
        {
            ArgumentNullException.ThrowIfNull(holds);
            IEnumerable<string> folders = (path ?? String.Empty).Split(separator, StringSplitOptions.RemoveEmptyEntries);
            return String.Join(separator, folders.Where(folder => !holds(folder.Trim().Trim('"'))));
        }
    }
}

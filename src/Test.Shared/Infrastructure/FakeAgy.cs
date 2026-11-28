namespace Test.Shared.Infrastructure
{
    using System;
    using System.IO;
    using System.Text;

    /// <summary>
    /// A fake <c>agy</c> executable for Antigravity tests: a POSIX shell script on Linux and macOS, a batch file on
    /// Windows. <c>--version</c> prints the configured version; any other invocation is counted and behaves as
    /// <see cref="FakeAgyIsolationEnum"/> describes. Disposing deletes its directory.
    /// </summary>
    public sealed class FakeAgy : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Path of the fake executable.
        /// </summary>
        public string Path { get; }

        #endregion

        #region Private-Members

        private readonly string _Directory;
        private readonly string _CounterPath;

        #endregion

        #region Constructors-and-Factories

        private FakeAgy(string directory, string path, string counterPath)
        {
            _Directory = directory;
            Path = path;
            _CounterPath = counterPath;
        }

        /// <summary>
        /// Write a fake agy.
        /// </summary>
        /// <param name="version">Version printed by <c>--version</c>.</param>
        /// <param name="isolation">Behavior of the isolation check.</param>
        /// <returns>The fake.</returns>
        public static FakeAgy Create(string version, FakeAgyIsolationEnum isolation)
        {
            string directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "armada-fake-agy-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string counter = System.IO.Path.Combine(directory, "calls.txt");
            string path;
            if (OperatingSystem.IsWindows())
            {
                path = System.IO.Path.Combine(directory, "agy.cmd");
                StringBuilder script = new StringBuilder();
                script.Append("@echo off\r\n");
                script.Append("if \"%~1\"==\"--version\" (\r\n  echo " + version + "\r\n  exit /b 0\r\n)\r\n");
                script.Append("echo run>>\"" + counter + "\"\r\n");
                switch (isolation)
                {
                    case FakeAgyIsolationEnum.Isolates:
                        script.Append("if not \"%AGY_CLI_FORCE_FILE_TOKEN_STORAGE%\"==\"true\" (\r\n  echo gemini-4-neon-high\r\n  exit /b 0\r\n)\r\n");
                        script.Append("mkdir \"%~2\\antigravity-cli\"\r\necho Error: Please sign in to view available models. 1>&2\r\nexit /b 1\r\n");
                        break;
                    case FakeAgyIsolationEnum.LeaksToKeyring:
                        script.Append("mkdir \"%~2\\antigravity-cli\"\r\necho gemini-4-neon-high\r\nexit /b 0\r\n");
                        break;
                    default:
                        script.Append("echo Error: Please sign in to view available models. 1>&2\r\nexit /b 1\r\n");
                        break;
                }
                File.WriteAllText(path, script.ToString());
            }
            else
            {
                path = System.IO.Path.Combine(directory, "agy");
                StringBuilder script = new StringBuilder();
                script.Append("#!/bin/sh\n");
                script.Append("if [ \"$1\" = \"--version\" ]; then echo '" + version + "'; exit 0; fi\n");
                script.Append("echo run >> '" + counter + "'\n");
                script.Append("dir=''\nprev=''\nfor a in \"$@\"; do if [ \"$prev\" = \"--gemini_dir\" ]; then dir=\"$a\"; fi; prev=\"$a\"; done\n");
                switch (isolation)
                {
                    case FakeAgyIsolationEnum.Isolates:
                        script.Append("if [ \"$AGY_CLI_FORCE_FILE_TOKEN_STORAGE\" != \"true\" ]; then echo gemini-4-neon-high; exit 0; fi\n");
                        script.Append("mkdir -p \"$dir/antigravity-cli\"\necho 'Error: Please sign in to view available models.' >&2\nexit 1\n");
                        break;
                    case FakeAgyIsolationEnum.LeaksToKeyring:
                        script.Append("mkdir -p \"$dir/antigravity-cli\"\necho gemini-4-neon-high\nexit 0\n");
                        break;
                    default:
                        script.Append("echo 'Error: Please sign in to view available models.' >&2\nexit 1\n");
                        break;
                }
                File.WriteAllText(path, script.ToString());
                MakeExecutable(path);
            }

            return new FakeAgy(directory, path, counter);
        }

        /// <summary>
        /// Write a fake agy that ignores its arguments, prints a recorded stream file and exits with a code.
        /// </summary>
        /// <param name="directory">Directory for the script.</param>
        /// <param name="streamFile">File whose lines are printed on stdout.</param>
        /// <param name="exitCode">Exit code.</param>
        /// <returns>The script path.</returns>
        public static string WriteStreamScript(string directory, string streamFile, int exitCode)
        {
            if (OperatingSystem.IsWindows())
            {
                string path = System.IO.Path.Combine(directory, "agy-stream.cmd");
                File.WriteAllText(path, "@echo off\r\ntype \"" + streamFile + "\"\r\nexit /b " + exitCode + "\r\n");
                return path;
            }
            else
            {
                string path = System.IO.Path.Combine(directory, "agy-stream");
                File.WriteAllText(path, "#!/bin/sh\ncat '" + streamFile + "'\nexit " + exitCode + "\n");
                MakeExecutable(path);
                return path;
            }
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// How many times the fake ran something other than <c>--version</c>.
        /// </summary>
        /// <returns>The count.</returns>
        public int IsolationRuns()
        {
            if (!File.Exists(_CounterPath)) return 0;
            int count = 0;
            foreach (string line in File.ReadAllLines(_CounterPath)) if (line.Trim().Length > 0) count++;
            return count;
        }

        /// <summary>
        /// Delete the fake's directory.
        /// </summary>
        public void Dispose()
        {
            try { if (Directory.Exists(_Directory)) Directory.Delete(_Directory, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        #endregion

        #region Private-Methods

        private static void MakeExecutable(string path)
        {
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        #endregion
    }
}

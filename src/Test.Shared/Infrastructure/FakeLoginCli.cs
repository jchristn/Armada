namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;

    /// <summary>
    /// A fake harness CLI for runtime login probe tests: a POSIX shell script on Linux and macOS, a batch file on Windows.
    /// Every run appends a line to a counter file, writes its arguments and environment to files, optionally waits, prints a
    /// recorded standard output and standard error, and exits with a recorded code. It never signs in or touches a real
    /// login. Disposing deletes its directory.
    /// </summary>
    public sealed class FakeLoginCli : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Path of the fake executable.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Directory holding the fake and its recordings.
        /// </summary>
        public string Directory { get; }

        /// <summary>
        /// How many times the fake ran.
        /// </summary>
        public int Runs
        {
            get
            {
                if (!File.Exists(_CounterPath)) return 0;
                return File.ReadAllLines(_CounterPath).Length;
            }
        }

        #endregion

        #region Private-Members

        private readonly string _CounterPath;
        private readonly string _ArgsPath;
        private readonly string _EnvPath;

        #endregion

        #region Constructors-and-Factories

        private FakeLoginCli(string directory, string path)
        {
            Directory = directory;
            Path = path;
            _CounterPath = System.IO.Path.Combine(directory, "runs.txt");
            _ArgsPath = System.IO.Path.Combine(directory, "args.txt");
            _EnvPath = System.IO.Path.Combine(directory, "env.txt");
        }

        /// <summary>
        /// Write a fake CLI.
        /// </summary>
        /// <param name="name">Executable name (for example claude).</param>
        /// <param name="stdout">Recorded standard output.</param>
        /// <param name="stderr">Recorded standard error.</param>
        /// <param name="exitCode">Exit code.</param>
        /// <param name="sleepSeconds">Seconds to wait before printing (to test deadlines), or 0.</param>
        /// <returns>The fake.</returns>
        public static FakeLoginCli Create(string name, string stdout, string stderr, int exitCode, int sleepSeconds = 0)
        {
            string directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "armada-fake-login-cli-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            string stdoutPath = System.IO.Path.Combine(directory, "stdout.txt");
            string stderrPath = System.IO.Path.Combine(directory, "stderr.txt");
            File.WriteAllText(stdoutPath, stdout ?? "", new UTF8Encoding(false));
            File.WriteAllText(stderrPath, stderr ?? "", new UTF8Encoding(false));
            string counter = System.IO.Path.Combine(directory, "runs.txt");
            string args = System.IO.Path.Combine(directory, "args.txt");
            string env = System.IO.Path.Combine(directory, "env.txt");

            string path;
            if (OperatingSystem.IsWindows())
            {
                path = System.IO.Path.Combine(directory, name + ".cmd");
                StringBuilder script = new StringBuilder();
                script.Append("@echo off\r\n");
                script.Append("echo run>>\"" + counter + "\"\r\n");
                script.Append("echo %*>\"" + args + "\"\r\n");
                script.Append("set>\"" + env + "\"\r\n");
                // The caller may give no environment at all: ping needs its full path then, and SystemRoot for its sockets.
                if (sleepSeconds > 0)
                {
                    script.Append("set \"SystemRoot=" + Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\"\r\n");
                    script.Append("\"" + System.IO.Path.Combine(Environment.SystemDirectory, "ping.exe") + "\" -n " + (sleepSeconds + 1) + " 127.0.0.1 >nul\r\n");
                }

                script.Append("type \"" + stdoutPath + "\"\r\n");
                script.Append("type \"" + stderrPath + "\" 1>&2\r\n");
                script.Append("exit /b " + exitCode + "\r\n");
                File.WriteAllText(path, script.ToString());
            }
            else
            {
                path = System.IO.Path.Combine(directory, name);
                StringBuilder script = new StringBuilder();
                script.Append("#!/bin/sh\n");
                script.Append("echo run >> '" + counter + "'\n");
                script.Append(": > '" + args + "'\nfor a in \"$@\"; do printf '%s\\n' \"$a\" >> '" + args + "'; done\n");
                script.Append("env > '" + env + "'\n");
                if (sleepSeconds > 0) script.Append("sleep " + sleepSeconds + "\n");
                script.Append("cat '" + stdoutPath + "'\n");
                script.Append("cat '" + stderrPath + "' >&2\n");
                script.Append("exit " + exitCode + "\n");
                File.WriteAllText(path, script.ToString());
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }

            return new FakeLoginCli(directory, path);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The arguments of the last run (one per line on POSIX; the raw line on Windows).
        /// </summary>
        /// <returns>The arguments text.</returns>
        public string LastArguments()
        {
            return File.Exists(_ArgsPath) ? File.ReadAllText(_ArgsPath) : "";
        }

        /// <summary>
        /// A variable of the last run's environment, or null.
        /// </summary>
        /// <param name="name">Variable name.</param>
        /// <returns>The value, or null.</returns>
        public string? LastEnvironment(string name)
        {
            if (!File.Exists(_EnvPath)) return null;
            foreach (string line in File.ReadAllLines(_EnvPath))
            {
                int equals = line.IndexOf('=');
                if (equals <= 0) continue;
                if (String.Equals(line.Substring(0, equals), name, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                    return line.Substring(equals + 1);
            }

            return null;
        }

        /// <summary>
        /// Delete the fake's directory.
        /// </summary>
        public void Dispose()
        {
            try { if (System.IO.Directory.Exists(Directory)) System.IO.Directory.Delete(Directory, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        #endregion
    }
}

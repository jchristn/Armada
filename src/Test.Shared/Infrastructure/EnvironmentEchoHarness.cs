namespace Test.Shared.Infrastructure
{
    using System;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// A fake harness CLI that records the arguments and environment it was launched with into a record file, drains its
    /// stdin and exits. A POSIX shell script on macOS and Linux, a .cmd file on Windows (named by explicit path, so the
    /// launcher runs it as given). Used to assert what a runtime login launch really passes to the child process.
    /// </summary>
    public static class EnvironmentEchoHarness
    {
        /// <summary>
        /// Write the harness into a directory.
        /// </summary>
        /// <param name="directory">Directory to write into (created when missing).</param>
        /// <param name="name">Executable base name, for example "claude".</param>
        /// <param name="recordFile">File the harness writes its record to.</param>
        /// <returns>The harness path.</returns>
        public static string Write(string directory, string name, string recordFile)
        {
            Directory.CreateDirectory(directory);
            if (OperatingSystem.IsWindows())
            {
                string path = Path.Combine(directory, name + ".cmd");
                StringBuilder script = new StringBuilder();
                script.Append("@echo off\r\n");
                script.Append("setlocal DisableDelayedExpansion\r\n");
                script.Append("set \"ECHO_OUT=" + recordFile + "\"\r\n");
                script.Append("type nul > \"%ECHO_OUT%\"\r\n");
                script.Append(":args\r\n");
                script.Append("if \"%~1\"==\"\" goto env\r\n");
                script.Append(">> \"%ECHO_OUT%\" echo ARG:%~1\r\n");
                script.Append("shift\r\n");
                script.Append("goto args\r\n");
                script.Append(":env\r\n");
                script.Append("for /f \"delims=\" %%L in ('set') do >> \"%ECHO_OUT%\" echo ENV:%%L\r\n");
                script.Append("more > nul\r\n");
                script.Append("echo done\r\n");
                File.WriteAllText(path, script.ToString());
                return path;
            }
            else
            {
                string path = Path.Combine(directory, name);
                StringBuilder script = new StringBuilder();
                script.Append("#!/bin/sh\n");
                script.Append("out='" + recordFile.Replace("'", "'\\''") + "'\n");
                script.Append(": > \"$out\"\n");
                script.Append("for a in \"$@\"; do printf 'ARG:%s\\n' \"$a\" >> \"$out\"; done\n");
                script.Append("env | while IFS= read -r line; do printf 'ENV:%s\\n' \"$line\" >> \"$out\"; done\n");
                script.Append("cat > /dev/null\n");
                script.Append("echo done\n");
                File.WriteAllText(path, script.ToString());
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                return path;
            }
        }

        /// <summary>
        /// Read a record the harness wrote.
        /// </summary>
        /// <param name="recordFile">The record file.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record.</returns>
        public static async Task<EnvironmentEchoRecord> ReadAsync(string recordFile, CancellationToken token = default)
        {
            EnvironmentEchoRecord record = new EnvironmentEchoRecord();
            string[] lines = await File.ReadAllLinesAsync(recordFile, token).ConfigureAwait(false);
            foreach (string line in lines)
            {
                if (line.StartsWith("ARG:", StringComparison.Ordinal))
                {
                    record.Arguments.Add(line.Substring(4));
                }
                else if (line.StartsWith("ENV:", StringComparison.Ordinal))
                {
                    string pair = line.Substring(4);
                    int equals = pair.IndexOf('=');
                    if (equals <= 0) continue;
                    record.Environment[pair.Substring(0, equals)] = pair.Substring(equals + 1);
                }
            }

            return record;
        }
    }
}

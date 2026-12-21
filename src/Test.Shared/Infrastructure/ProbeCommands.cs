namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Text.Json;

    /// <summary>
    /// Custom usage probe configurations (an executable and its arguments) that do the same on every platform: small POSIX
    /// commands on Linux and macOS, and cmd.exe or a PowerShell script file on Windows, where those programs do not exist.
    /// </summary>
    internal static class ProbeCommands
    {
        /// <summary>
        /// A probe that prints a text and ends with 0.
        /// </summary>
        /// <param name="text">What it prints.</param>
        /// <returns>The configuration.</returns>
        internal static string Print(string text)
        {
            if (!OperatingSystem.IsWindows()) return Json("/bin/echo", text);
            // From a file: a command line has no safe way through cmd.exe for JSON.
            return Json("cmd.exe", "/d", "/c", "type", Write("answer.txt", text));
        }

        /// <summary>
        /// A probe that writes to standard error and fails.
        /// </summary>
        /// <param name="standardError">What it writes.</param>
        /// <param name="exitCode">Its exit code.</param>
        /// <returns>The configuration.</returns>
        internal static string Fail(string standardError, int exitCode)
        {
            string message = Write("error.txt", standardError + "\n");
            if (!OperatingSystem.IsWindows()) return Json("/bin/sh", "-c", "cat " + Quote(message) + " >&2; exit " + exitCode);
            return Json("cmd.exe", "/d", "/c", Write("fail.cmd", "@echo off\r\ntype \"" + message + "\" 1>&2\r\nexit " + exitCode + "\r\n"));
        }

        /// <summary>
        /// A probe that writes its process id and then runs for ten minutes.
        /// </summary>
        /// <param name="pidFile">Where its process id goes.</param>
        /// <param name="childFile">Where the process id of a child that runs as long goes, or null for no child.</param>
        /// <returns>The configuration.</returns>
        internal static string Hold(string pidFile, string? childFile = null)
        {
            if (!OperatingSystem.IsWindows())
            {
                if (childFile == null) return Json("/bin/sh", "-c", "echo $$ > " + Quote(pidFile) + "; sleep 600");
                return Json("/bin/sh", "-c", "sleep 600 & echo $! > " + Quote(childFile) + "; echo $$ > " + Quote(pidFile) + "; wait");
            }

            string script = String.Empty;
            if (childFile != null)
                script = "$child = Start-Process -FilePath ping.exe -ArgumentList '-n','600','127.0.0.1' -NoNewWindow -PassThru\r\n" + WritePid("$child.Id", childFile);
            return PowerShell(script + WritePid("$PID", pidFile) + "Start-Sleep -Seconds 600\r\n");
        }

        /// <summary>
        /// A probe that writes its process id, waits and then prints a text.
        /// </summary>
        /// <param name="pidFile">Where its process id goes.</param>
        /// <param name="seconds">How long it waits.</param>
        /// <param name="text">What it prints.</param>
        /// <returns>The configuration.</returns>
        internal static string PrintLater(string pidFile, int seconds, string text)
        {
            if (!OperatingSystem.IsWindows()) return Json("/bin/sh", "-c", "echo $$ > " + Quote(pidFile) + "; sleep " + seconds + "; echo " + Quote(text));
            return PowerShell(WritePid("$PID", pidFile) + "Start-Sleep -Seconds " + seconds + "\r\n[Console]::Out.Write(" + PowerShellQuote(text) + ")\r\n");
        }

        private static string PowerShell(string script)
        {
            return Json("powershell.exe", "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", Write("probe.ps1", script));
        }

        private static string WritePid(string expression, string file)
        {
            return "[IO.File]::WriteAllText(" + PowerShellQuote(file) + ", [string]" + expression + ")\r\n";
        }

        private static string Write(string name, string text)
        {
            string path = Path.Combine(TestTemp.NewDirectory("probe_command"), name);
            File.WriteAllText(path, text, new UTF8Encoding(false));
            return path;
        }

        private static string Json(string executable, params string[] arguments)
        {
            return "{\"executable\":" + JsonSerializer.Serialize(executable) + ",\"arguments\":" + JsonSerializer.Serialize(new List<string>(arguments)) + "}";
        }

        private static string Quote(string text)
        {
            return "'" + text.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
        }

        private static string PowerShellQuote(string text)
        {
            return "'" + text.Replace("'", "''", StringComparison.Ordinal) + "'";
        }
    }
}

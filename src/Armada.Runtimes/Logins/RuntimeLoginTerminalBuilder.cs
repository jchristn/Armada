namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using ShellLaunch = Armada.Core.Hosting.ShellLaunch;

    /// <summary>
    /// Builds the terminal launch that runs a login's sign-in command on this host (ML-10.2): Terminal on macOS through a
    /// launcher script; Windows Terminal, then a PowerShell window, on Windows (the script travels as an encoded command, so
    /// nothing is written to disk); the first of x-terminal-emulator, gnome-terminal, konsole and xterm on Linux (the script
    /// is one sh -c argument). Every value is quoted by <see cref="RuntimeLoginShellQuoting"/> and every program receives its
    /// arguments one by one, so a directory or name never reaches a shell unquoted. The script holds only the login's
    /// directory variables and the harness command, never a token or key. Thread safe (stateless).
    /// </summary>
    public static class RuntimeLoginTerminalBuilder
    {
        #region Private-Members

        private static readonly Regex _SafeName = new Regex("^[A-Za-z0-9_-]{1,64}$", RegexOptions.CultureInvariant);
        private const string _FinishedPosix = "The sign-in command finished (exit %s). Choose Verify in Armada Harbor, then close this window.";
        private const string _FinishedPowerShell = "The sign-in command finished. Choose Verify in Armada Harbor, then close this window.";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the plan for a host platform.
        /// </summary>
        /// <param name="platform">The host platform; Unknown is refused.</param>
        /// <param name="workingDirectory">The folder the terminal starts in, absolute in the host's form.</param>
        /// <param name="command">The sign-in command with the login's variables.</param>
        /// <param name="launcherDirectory">Folder for the launcher script (used on macOS), absolute in the host's form.</param>
        /// <param name="launcherName">File name of the launcher script without extension: letters, digits, '_' and '-'.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">A value is null or empty.</exception>
        /// <exception cref="ArgumentException">launcherName has other characters.</exception>
        /// <exception cref="PlatformNotSupportedException">platform is Unknown.</exception>
        public static RuntimeLoginTerminalPlan Build(HostPlatformEnum platform, string workingDirectory, RuntimeLoginSignInCommand command, string launcherDirectory, string launcherName)
        {
            if (String.IsNullOrWhiteSpace(workingDirectory)) throw new ArgumentNullException(nameof(workingDirectory));
            if (command == null) throw new ArgumentNullException(nameof(command));
            if (String.IsNullOrWhiteSpace(command.Executable)) throw new ArgumentNullException(nameof(command));
            if (String.IsNullOrWhiteSpace(launcherDirectory)) throw new ArgumentNullException(nameof(launcherDirectory));
            if (String.IsNullOrWhiteSpace(launcherName)) throw new ArgumentNullException(nameof(launcherName));
            if (!_SafeName.IsMatch(launcherName)) throw new ArgumentException("The launcher name may hold only letters, digits, '_' and '-'.", nameof(launcherName));

            switch (platform)
            {
                case HostPlatformEnum.MacOs:
                    return BuildMacOs(workingDirectory, command, launcherDirectory, launcherName);
                case HostPlatformEnum.Windows:
                    return BuildWindows(workingDirectory, command);
                case HostPlatformEnum.Linux:
                    return BuildLinux(workingDirectory, command);
                case HostPlatformEnum.Unknown:
                default:
                    throw new PlatformNotSupportedException("Opening a terminal is not supported on an unknown platform.");
            }
        }

        /// <summary>
        /// The POSIX sh script a macOS or Linux terminal runs: change to the folder, run the command, then wait for Return
        /// so the operator can read the outcome.
        /// </summary>
        /// <param name="workingDirectory">The folder.</param>
        /// <param name="command">The command as POSIX sh text.</param>
        /// <returns>The script, one command per line.</returns>
        /// <exception cref="ArgumentNullException">A value is null or empty.</exception>
        public static string PosixScript(string workingDirectory, string command)
        {
            if (String.IsNullOrWhiteSpace(workingDirectory)) throw new ArgumentNullException(nameof(workingDirectory));
            if (String.IsNullOrWhiteSpace(command)) throw new ArgumentNullException(nameof(command));
            StringBuilder script = new StringBuilder();
            script.Append("cd ").Append(RuntimeLoginShellQuoting.Posix(workingDirectory)).Append(" || exit 1\n");
            script.Append(command).Append('\n');
            script.Append("status=$?\n");
            script.Append("printf '\\n").Append(_FinishedPosix).Append("\\nPress Return to close. ' \"$status\"\n");
            script.Append("read -r answer\n");
            script.Append("exit \"$status\"\n");
            return script.ToString();
        }

        /// <summary>
        /// The PowerShell script a Windows terminal runs: change to the folder, run the command, then say what to do next.
        /// The window stays open (-NoExit).
        /// </summary>
        /// <param name="workingDirectory">The folder.</param>
        /// <param name="command">The command as PowerShell text.</param>
        /// <returns>The script, one statement per line.</returns>
        /// <exception cref="ArgumentNullException">A value is null or empty.</exception>
        public static string PowerShellScript(string workingDirectory, string command)
        {
            if (String.IsNullOrWhiteSpace(workingDirectory)) throw new ArgumentNullException(nameof(workingDirectory));
            if (String.IsNullOrWhiteSpace(command)) throw new ArgumentNullException(nameof(command));
            StringBuilder script = new StringBuilder();
            script.Append("Set-Location -LiteralPath ").Append(QuotePowerShell(workingDirectory)).Append('\n');
            script.Append(command).Append('\n');
            script.Append("Write-Host ''\n");
            script.Append("Write-Host '").Append(_FinishedPowerShell).Append("'\n");
            return script.ToString();
        }

        /// <summary>
        /// Encode a PowerShell script for <c>-EncodedCommand</c> (base64 of UTF-16LE), which carries any character without
        /// another round of quoting.
        /// </summary>
        /// <param name="script">The script.</param>
        /// <returns>The encoded script.</returns>
        /// <exception cref="ArgumentNullException">script is null.</exception>
        public static string EncodePowerShell(string script)
        {
            if (script == null) throw new ArgumentNullException(nameof(script));
            return Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        }

        #endregion

        #region Private-Methods

        private static RuntimeLoginTerminalPlan BuildMacOs(string workingDirectory, RuntimeLoginSignInCommand command, string launcherDirectory, string launcherName)
        {
            string text = RuntimeLoginSignInBuilder.RenderFor(command, HostShellEnum.Posix)!;
            string scriptPath = launcherDirectory.TrimEnd('/') + "/" + launcherName + ".command";
            RuntimeLoginTerminalPlan plan = new RuntimeLoginTerminalPlan
            {
                Platform = HostPlatformEnum.MacOs,
                WorkingDirectory = workingDirectory,
                Command = text,
                ScriptPath = scriptPath,
                ScriptContents = "#!/bin/sh\n" + PosixScript(workingDirectory, text)
            };

            // open hands off to Terminal and exits at once; waiting on it reports a missing Terminal as a failure.
            plan.Launches.Add(new ShellLaunch { FileName = "open", Arguments = new List<string> { "-a", "Terminal", scriptPath }, WorkingDirectory = workingDirectory, WaitForExitMs = 10000 });
            return plan;
        }

        private static RuntimeLoginTerminalPlan BuildWindows(string workingDirectory, RuntimeLoginSignInCommand command)
        {
            string text = RuntimeLoginSignInBuilder.RenderFor(command, HostShellEnum.PowerShell)!;
            string encoded = EncodePowerShell(PowerShellScript(workingDirectory, text));
            RuntimeLoginTerminalPlan plan = new RuntimeLoginTerminalPlan
            {
                Platform = HostPlatformEnum.Windows,
                WorkingDirectory = workingDirectory,
                Command = text
            };

            // Windows Terminal reads ';' as a separator between its own commands, so a folder with one skips it.
            if (workingDirectory.IndexOf(';') < 0)
            {
                plan.Launches.Add(new ShellLaunch
                {
                    FileName = "wt.exe",
                    Arguments = new List<string> { "-d", workingDirectory, "powershell.exe", "-NoExit", "-EncodedCommand", encoded },
                    WorkingDirectory = workingDirectory
                });
            }

            // The shell starts a console program in a window of its own.
            plan.Launches.Add(new ShellLaunch
            {
                FileName = "powershell.exe",
                Arguments = new List<string> { "-NoExit", "-EncodedCommand", encoded },
                WorkingDirectory = workingDirectory,
                UseShellExecute = true
            });
            return plan;
        }

        private static RuntimeLoginTerminalPlan BuildLinux(string workingDirectory, RuntimeLoginSignInCommand command)
        {
            string text = RuntimeLoginSignInBuilder.RenderFor(command, HostShellEnum.Posix)!;
            string script = PosixScript(workingDirectory, text);
            RuntimeLoginTerminalPlan plan = new RuntimeLoginTerminalPlan
            {
                Platform = HostPlatformEnum.Linux,
                WorkingDirectory = workingDirectory,
                Command = text
            };

            plan.Launches.Add(new ShellLaunch { FileName = "x-terminal-emulator", Arguments = new List<string> { "-e", "sh", "-c", script }, WorkingDirectory = workingDirectory });
            plan.Launches.Add(new ShellLaunch { FileName = "gnome-terminal", Arguments = new List<string> { "--working-directory=" + workingDirectory, "--", "sh", "-c", script }, WorkingDirectory = workingDirectory });
            plan.Launches.Add(new ShellLaunch { FileName = "konsole", Arguments = new List<string> { "--workdir", workingDirectory, "-e", "sh", "-c", script }, WorkingDirectory = workingDirectory });
            plan.Launches.Add(new ShellLaunch { FileName = "xterm", Arguments = new List<string> { "-e", "sh", "-c", script }, WorkingDirectory = workingDirectory });
            return plan;
        }

        private static string QuotePowerShell(string value)
        {
            string quoted = RuntimeLoginShellQuoting.PowerShell(value);
            return quoted.StartsWith("'", StringComparison.Ordinal) ? quoted : "'" + quoted + "'";
        }

        #endregion
    }
}

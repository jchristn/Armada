namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Armada.Core.Models;

    /// <summary>
    /// How a harness starts a stdio tool server that holds secrets, when the harness's configuration is on a command line or in
    /// the workspace (AG-8.5). The values go into a start script in the run's private directory, which only its owner can read
    /// and which goes with the run. The configuration names the script, so it holds no value, and the run itself gets none.
    /// </summary>
    public sealed class ToolServerStart
    {
        /// <summary>
        /// Command the harness starts.
        /// </summary>
        public string Command { get; private set; } = "";

        /// <summary>
        /// Its arguments.
        /// </summary>
        public List<string> Arguments { get; private set; } = new List<string>();

        private ToolServerStart()
        {
        }

        /// <summary>
        /// Work out the start of one server, adding its script to the plan when it holds secrets.
        /// </summary>
        /// <param name="entry">Server of the run, a stdio one.</param>
        /// <param name="directory">The run's private directory.</param>
        /// <param name="plan">Plan of the launch.</param>
        /// <returns>The start.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown on Windows when a value cannot be written in a command script.</exception>
        public static ToolServerStart For(ToolServerLaunchEntry entry, string directory, CaptainLaunchIsolationPlan plan)
        {
            ArgumentNullException.ThrowIfNull(entry);
            ArgumentNullException.ThrowIfNull(directory);
            ArgumentNullException.ThrowIfNull(plan);
            ToolServerStart start = new ToolServerStart { Command = entry.Command ?? "", Arguments = entry.Arguments.ToList() };
            if (entry.SecretEnvironment.Count == 0) return start;
            bool windows = OperatingSystem.IsWindows();
            string name = "tool-" + entry.Name + (windows ? ".cmd" : ".sh");
            string path = System.IO.Path.Combine(directory, name);
            plan.FilesToWrite.Add(new IsolationConfigFile(name, windows ? WindowsScript(entry) : ShellScript(entry)));
            start.Command = windows ? "cmd.exe" : "/bin/sh";
            start.Arguments = windows ? new List<string> { "/d", "/c", path } : new List<string> { path };
            return start;
        }

        private static string ShellScript(ToolServerLaunchEntry entry)
        {
            StringBuilder text = new StringBuilder("#!/bin/sh\n");
            foreach (KeyValuePair<string, string> variable in entry.SecretEnvironment)
                text.Append(variable.Key).Append('=').Append(Quote(variable.Value)).Append("\nexport ").Append(variable.Key).Append('\n');
            text.Append("exec ").Append(Quote(entry.Command ?? ""));
            foreach (string argument in entry.Arguments) text.Append(' ').Append(Quote(argument));
            return text.Append('\n').ToString();
        }

        private static string WindowsScript(ToolServerLaunchEntry entry)
        {
            StringBuilder text = new StringBuilder("@echo off\r\nsetlocal DisableDelayedExpansion\r\n");
            foreach (KeyValuePair<string, string> variable in entry.SecretEnvironment)
                text.Append("set \"").Append(variable.Key).Append('=').Append(Plain(variable.Value, entry.Name)).Append("\"\r\n");
            text.Append('"').Append(Plain(entry.Command ?? "", entry.Name)).Append('"');
            foreach (string argument in entry.Arguments) text.Append(" \"").Append(Plain(argument, entry.Name)).Append('"');
            return text.Append("\r\n").ToString();
        }

        private static string Quote(string value)
        {
            return "'" + value.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
        }

        private static string Plain(string value, string server)
        {
            if (value.IndexOfAny(new[] { '"', '\r', '\n' }) >= 0)
                throw new InvalidOperationException("Tool server " + server + " cannot be started on Windows: one of its values or arguments holds a quote or a line break.");
            return value.Replace("%", "%%", StringComparison.Ordinal);
        }
    }
}

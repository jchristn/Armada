namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;

    /// <summary>
    /// Names the commands a captain's process on this host is waiting for, so that a stage stopped for time says what hung.
    /// It reads the process table, which works for every runtime, also one whose output does not name its commands.
    /// </summary>
    public static class RunningCommands
    {
        private const int _MaxCommands = 2;
        private const int _MaxLength = 160;
        private const int _ReadTimeoutMs = 5000;

        /// <summary>
        /// The innermost commands below a process, the last started first, for example
        /// "node --test lib/app.test.js (for 14:02)".
        /// </summary>
        /// <param name="processId">The captain's process on this host.</param>
        /// <returns>The commands with secrets removed, or null when there are none or they cannot be read (Windows).</returns>
        public static string? Describe(int processId)
        {
            return processId <= 0 || OperatingSystem.IsWindows() ? null : Describe(ReadTable(), processId);
        }

        /// <summary>
        /// As <see cref="Describe(int)"/>, from a process table.
        /// </summary>
        /// <param name="table">Lines of "pid ppid elapsed command".</param>
        /// <param name="processId">The captain's process.</param>
        /// <returns>The commands, or null when there are none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when table is null.</exception>
        internal static string? Describe(IEnumerable<string> table, int processId)
        {
            ArgumentNullException.ThrowIfNull(table);
            Dictionary<int, string[]> rows = new Dictionary<int, string[]>();
            Dictionary<int, List<int>> children = new Dictionary<int, List<int>>();
            foreach (string line in table)
            {
                string[] fields = line.Split(' ', 4, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (fields.Length < 4 || !TryId(fields[0], out int id) || !TryId(fields[1], out int parent) || id == parent) continue;
                rows[id] = fields;
                if (!children.TryGetValue(parent, out List<int>? siblings)) children[parent] = siblings = new List<int>();
                siblings.Add(id);
            }

            List<string[]> innermost = new List<string[]>();
            HashSet<int> seen = new HashSet<int> { processId };
            Queue<int> open = new Queue<int>(seen);
            while (open.TryDequeue(out int id))
            {
                if (children.TryGetValue(id, out List<int>? below))
                    foreach (int child in below.Where(seen.Add)) open.Enqueue(child);
                else if (id != processId) innermost.Add(rows[id]);
            }

            if (innermost.Count == 0) return null;
            return String.Join(", ", innermost.OrderBy(row => Seconds(row[2])).Take(_MaxCommands).Select(row => Shorten(row[3]) + " (for " + row[2] + ")"));
        }

        private static bool TryId(string text, out int id)
        {
            return Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id);
        }

        private static string Shorten(string command)
        {
            string safe = SecretRedactor.Redact(command);
            return safe.Length <= _MaxLength ? safe : safe.Substring(0, _MaxLength) + "...";
        }

        // ps writes the time as [[days-]hours:]minutes:seconds.
        private static long Seconds(string elapsed)
        {
            string[] days = elapsed.Split('-');
            long time = 0;
            foreach (string part in days[^1].Split(':')) time = time * 60 + Number(part);
            return time + (days.Length == 2 ? Number(days[0]) * 86400 : 0);
        }

        private static long Number(string text)
        {
            return Int64.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long value) ? value : 0;
        }

        private static IEnumerable<string> ReadTable()
        {
            try
            {
                ProcessStartInfo start = new ProcessStartInfo("ps") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
                foreach (string argument in new[] { "-A", "-ww", "-o", "pid=,ppid=,etime=,command=" }) start.ArgumentList.Add(argument);
                using Process? process = Process.Start(start);
                if (process == null) return Array.Empty<string>();
                System.Threading.Tasks.Task<string> output = process.StandardOutput.ReadToEndAsync();
                if (output.Wait(_ReadTimeoutMs)) return output.Result.Split('\n');
                process.Kill();
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException || ex is AggregateException)
            {
                // Without a process table the reason stays as it is.
            }

            return Array.Empty<string>();
        }
    }
}

namespace Armada.Runtimes.Logins
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The user's login Keychain on macOS, reached through <c>/usr/bin/security</c> the way Claude Code does. Secrets are
    /// written on the tool's standard input (interactive mode with a hex-encoded password), never in argv, and are never
    /// logged. Every call is bounded by <see cref="TimeoutSeconds"/>. On any other OS every call throws
    /// <see cref="PlatformNotSupportedException"/>. Thread safe.
    /// </summary>
    public class SecurityKeychain : IClaudeKeychain
    {
        #region Public-Members

        /// <summary>
        /// Path of the security tool. Default <c>/usr/bin/security</c>.
        /// </summary>
        public string ToolPath
        {
            get => _ToolPath;
            set => _ToolPath = String.IsNullOrWhiteSpace(value) ? "/usr/bin/security" : value.Trim();
        }

        /// <summary>
        /// Deadline for one Keychain call, in seconds. Default 30, clamped to 1..300. A locked Keychain prompt that is not
        /// answered in time fails the call with an <see cref="IOException"/>.
        /// </summary>
        public int TimeoutSeconds
        {
            get => _TimeoutSeconds;
            set => _TimeoutSeconds = value < 1 ? 1 : (value > 300 ? 300 : value);
        }

        /// <summary>
        /// Most characters accepted from one read. Default 1048576 (1 MiB), clamped to 1024..16777216.
        /// </summary>
        public int MaximumReadChars
        {
            get => _MaximumReadChars;
            set => _MaximumReadChars = value < 1024 ? 1024 : (value > 16777216 ? 16777216 : value);
        }

        #endregion

        #region Private-Members

        private const int _ItemNotFound = 44;
        private static readonly Regex _AccountPattern = new Regex("^[a-zA-Z0-9._-]+$", RegexOptions.CultureInvariant);
        private string _ToolPath = "/usr/bin/security";
        private int _TimeoutSeconds = 30;
        private int _MaximumReadChars = 1024 * 1024;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public SecurityKeychain()
        {
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        /// <exception cref="PlatformNotSupportedException">Not running on macOS.</exception>
        public async Task<string?> ReadAsync(string service, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(service)) throw new ArgumentNullException(nameof(service));
            RequireMacOs();
            using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(TimeSpan.FromSeconds(_TimeoutSeconds));
            using Process process = Start(false, "find-generic-password", "-s", service, "-w");
            try
            {
                Task<string> errors = process.StandardError.ReadToEndAsync(deadline.Token);
                string? value = await ReadBoundedAsync(process.StandardOutput, deadline.Token, token).ConfigureAwait(false);
                await WaitAsync(process, deadline.Token, token).ConfigureAwait(false);
                await errors.ConfigureAwait(false);
                if (process.ExitCode == _ItemNotFound) return null;
                if (process.ExitCode != 0) throw new IOException("The Keychain could not be read. Unlock the login keychain and retry.");
                if (value == null) throw new IOException("The Keychain item is larger than the accepted size.");
                return value.Trim();
            }
            finally { Stop(process); }
        }

        /// <inheritdoc />
        /// <exception cref="PlatformNotSupportedException">Not running on macOS.</exception>
        public async Task WriteAsync(string service, string credential, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(service)) throw new ArgumentNullException(nameof(service));
            if (credential == null) throw new ArgumentNullException(nameof(credential));
            RequireMacOs();
            if (service.IndexOfAny(new[] { '"', '\\', '\n', '\r' }) >= 0) throw new ArgumentException("The Keychain service name contains characters that cannot be quoted.", nameof(service));
            using (CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                deadline.CancelAfter(TimeSpan.FromSeconds(_TimeoutSeconds));
                using Process process = Start(true, "-i");
                try
                {
                    Task<string> output = process.StandardOutput.ReadToEndAsync(deadline.Token);
                    Task<string> errors = process.StandardError.ReadToEndAsync(deadline.Token);
                    string command = "add-generic-password -U -a \"" + Account() + "\" -s \"" + service + "\" -X \""
                        + Convert.ToHexString(Encoding.UTF8.GetBytes(credential)) + "\"";
                    await process.StandardInput.WriteLineAsync(command.AsMemory(), deadline.Token).ConfigureAwait(false);
                    process.StandardInput.Close();
                    await WaitAsync(process, deadline.Token, token).ConfigureAwait(false);
                    await output.ConfigureAwait(false);
                    await errors.ConfigureAwait(false);
                    if (process.ExitCode != 0) throw new InvalidOperationException("The Keychain rejected the login. Unlock the login keychain and retry.");
                }
                finally { Stop(process); }
            }

            string? stored = await ReadAsync(service, token).ConfigureAwait(false);
            if (!String.Equals(stored, credential.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException("The Keychain did not retain the login. Unlock the login keychain and retry.");
        }

        /// <inheritdoc />
        /// <exception cref="PlatformNotSupportedException">Not running on macOS.</exception>
        public async Task DeleteAsync(string service, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(service)) throw new ArgumentNullException(nameof(service));
            RequireMacOs();
            using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(TimeSpan.FromSeconds(_TimeoutSeconds));
            using Process process = Start(false, "delete-generic-password", "-s", service, "-a", Account());
            try
            {
                Task<string> output = process.StandardOutput.ReadToEndAsync(deadline.Token);
                Task<string> errors = process.StandardError.ReadToEndAsync(deadline.Token);
                await WaitAsync(process, deadline.Token, token).ConfigureAwait(false);
                await output.ConfigureAwait(false);
                await errors.ConfigureAwait(false);
                if (process.ExitCode != 0 && process.ExitCode != _ItemNotFound)
                    throw new IOException("The login's Keychain item could not be deleted. Unlock the login keychain and retry.");
            }
            finally { Stop(process); }
        }

        /// <summary>
        /// The Keychain account Claude Code files its items under: the USER variable or the OS user name when it is a plain
        /// name, otherwise <c>claude-code-user</c>.
        /// </summary>
        /// <returns>The account name.</returns>
        public static string Account()
        {
            string? user = Environment.GetEnvironmentVariable("USER");
            if (String.IsNullOrEmpty(user)) user = Environment.UserName;
            return !String.IsNullOrEmpty(user) && _AccountPattern.IsMatch(user) ? user : "claude-code-user";
        }

        #endregion

        #region Private-Methods

        private static void RequireMacOs()
        {
            if (!OperatingSystem.IsMacOS()) throw new PlatformNotSupportedException("Keychain access is available on macOS only.");
        }

        private Process Start(bool input, params string[] arguments)
        {
            ProcessStartInfo info = new ProcessStartInfo(_ToolPath)
            {
                UseShellExecute = false,
                RedirectStandardInput = input,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            foreach (string argument in arguments) info.ArgumentList.Add(argument);
            Process process = new Process { StartInfo = info };
            process.Start();
            return process;
        }

        private async Task<string?> ReadBoundedAsync(StreamReader reader, CancellationToken deadline, CancellationToken caller)
        {
            char[] buffer = new char[_MaximumReadChars + 1];
            int count = 0;
            try
            {
                while (count < buffer.Length)
                {
                    int read = await reader.ReadAsync(buffer.AsMemory(count), deadline).ConfigureAwait(false);
                    if (read == 0) break;
                    count += read;
                }
            }
            catch (OperationCanceledException) when (!caller.IsCancellationRequested)
            {
                throw new IOException("The Keychain did not respond. Unlock the login keychain and retry.");
            }

            return count > _MaximumReadChars ? null : new string(buffer, 0, count);
        }

        private static async Task WaitAsync(Process process, CancellationToken deadline, CancellationToken caller)
        {
            try { await process.WaitForExitAsync(deadline).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!caller.IsCancellationRequested)
            {
                throw new IOException("The Keychain did not respond. Unlock the login keychain and retry.");
            }
        }

        private static void Stop(Process process)
        {
            try { if (!process.HasExited) process.Kill(true); }
            catch (InvalidOperationException) { }
        }

        #endregion
    }
}

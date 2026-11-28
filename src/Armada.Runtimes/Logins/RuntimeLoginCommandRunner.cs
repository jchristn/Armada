namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Runs a harness status command for a login probe: no shell, arguments as a list, standard input closed, the given
    /// environment only, bounded output and a hard deadline after which the process tree is killed. Windows npm shims are
    /// resolved through <see cref="CliExecutableResolver"/> so arguments never pass through cmd.exe. Thread safe.
    /// </summary>
    public class RuntimeLoginCommandRunner
    {
        #region Public-Members

        /// <summary>
        /// Most characters kept from each output stream. Default 65536, minimum 1024.
        /// </summary>
        public int MaxOutputCharacters
        {
            get => _MaxOutputCharacters;
            set => _MaxOutputCharacters = value < 1024 ? 1024 : value;
        }

        /// <summary>
        /// Resolves commands for a direct launch. Default <see cref="CliExecutableResolver.Default"/>.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public CliExecutableResolver Resolver
        {
            get => _Resolver;
            set => _Resolver = value ?? throw new ArgumentNullException(nameof(Resolver));
        }

        #endregion

        #region Private-Members

        private int _MaxOutputCharacters = 65536;
        private CliExecutableResolver _Resolver = CliExecutableResolver.Default;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run a command and wait for it, its deadline or cancellation.
        /// </summary>
        /// <param name="executable">Command name or path.</param>
        /// <param name="arguments">Arguments.</param>
        /// <param name="environment">The complete child environment; null inherits this process's.</param>
        /// <param name="workingDirectory">Working directory, or null for the temp folder.</param>
        /// <param name="timeout">Deadline.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The outcome.</returns>
        /// <exception cref="ArgumentNullException">executable or arguments is null.</exception>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public async Task<RuntimeLoginCommandOutcome> RunAsync(
            string executable,
            IEnumerable<string> arguments,
            IDictionary<string, string?>? environment,
            string? workingDirectory,
            TimeSpan timeout,
            CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(executable)) throw new ArgumentNullException(nameof(executable));
            if (arguments == null) throw new ArgumentNullException(nameof(arguments));
            token.ThrowIfCancellationRequested();

            RuntimeLoginCommandOutcome outcome = new RuntimeLoginCommandOutcome();
            ResolvedCliCommand resolved;
            try
            {
                resolved = _Resolver.ResolveForLaunch(executable);
            }
            catch (CliLauncherNotSupportedException)
            {
                outcome.NotStarted = true;
                return outcome;
            }

            ProcessStartInfo start = new ProcessStartInfo(resolved.FileName)
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = String.IsNullOrWhiteSpace(workingDirectory) ? Path.GetTempPath() : workingDirectory
            };
            foreach (string prefix in resolved.PrefixArguments) start.ArgumentList.Add(prefix);
            foreach (string argument in arguments) start.ArgumentList.Add(argument);
            if (environment != null)
            {
                start.Environment.Clear();
                foreach (KeyValuePair<string, string?> entry in environment)
                {
                    if (entry.Value != null) start.Environment[entry.Key] = entry.Value;
                }
            }

            using (CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(token))
            using (Process process = new Process { StartInfo = start })
            {
                deadline.CancelAfter(timeout);
                try
                {
                    if (!process.Start())
                    {
                        outcome.NotStarted = true;
                        return outcome;
                    }
                }
                catch (Exception ex) when (ex is Win32Exception || ex is FileNotFoundException || ex is DirectoryNotFoundException || ex is InvalidOperationException)
                {
                    outcome.NotStarted = true;
                    return outcome;
                }

                try
                {
                    process.StandardInput.Close();
                    Task<string> stdout = ReadBoundedAsync(process.StandardOutput, deadline.Token);
                    Task<string> stderr = ReadBoundedAsync(process.StandardError, deadline.Token);
                    await Task.WhenAll(stdout, stderr, process.WaitForExitAsync(deadline.Token)).ConfigureAwait(false);
                    outcome.Stdout = await stdout.ConfigureAwait(false);
                    outcome.Stderr = await stderr.ConfigureAwait(false);
                    outcome.ExitCode = process.ExitCode;
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    outcome.TimedOut = true;
                }
                finally
                {
                    if (!process.HasExited)
                    {
                        try { process.Kill(true); }
                        catch (InvalidOperationException) { }
                        catch (Win32Exception) { }
                        await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
                    }
                }
            }

            token.ThrowIfCancellationRequested();
            return outcome;
        }

        #endregion

        #region Private-Methods

        private async Task<string> ReadBoundedAsync(StreamReader reader, CancellationToken token)
        {
            char[] buffer = new char[1024];
            StringBuilder result = new StringBuilder();
            int count;
            while ((count = await reader.ReadAsync(buffer.AsMemory(), token).ConfigureAwait(false)) > 0)
            {
                if (result.Length < _MaxOutputCharacters) result.Append(buffer, 0, Math.Min(count, _MaxOutputCharacters - result.Length));
            }

            return result.ToString();
        }

        #endregion
    }
}

namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Looks through commits for the values of secrets that this computer can read. The Admiral and a Harbor use it, each for what it
    /// holds, so no value leaves its place. The output of git is read here and goes nowhere: the usual way to run a command would have
    /// cut the values out of it. Thread safe.
    /// </summary>
    internal sealed class CommitSecretSearch
    {
        /// <summary>
        /// Most characters of changes that are read for one push.
        /// </summary>
        internal const long DefaultMaxCharacters = 256L * 1024 * 1024;

        private readonly ISecretProvider? _Provider;

        internal CommitSecretSearch(ISecretProvider? provider)
        {
            _Provider = provider;
        }

        /// <summary>
        /// Looks through the commits of a repository on this computer.
        /// </summary>
        /// <param name="tenantId">Tenant of the secrets.</param>
        /// <param name="range">The commits.</param>
        /// <param name="secrets">The secrets to look for.</param>
        /// <param name="token">Cancellation token.</param>
        internal async Task<CommitSecretSearchResult> RunAsync(string tenantId, CommitSecretRange range, IReadOnlyCollection<SecretReference> secrets, CancellationToken token)
        {
            CommitSecretSearchResult result = new CommitSecretSearchResult();
            Dictionary<string, CommitSecretPieces> values = await ReadAsync(tenantId, secrets, result, token).ConfigureAwait(false);
            if (result.Unreadable != null || values.Count == 0 && range.Known.Count == 0) return result;
            CommitSecretScanner scanner = new CommitSecretScanner(values, KnownOf(range));
            result.Stopped = !await ReadCommitsAsync(range, scanner, token).ConfigureAwait(false);
            result.Finding = scanner.Found;
            result.Characters = scanner.Characters;
            return result;
        }

        internal static Dictionary<string, CommitSecretFinding> KnownOf(CommitSecretRange range)
        {
            return range.Known.GroupBy(k => k.Commit, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        }

        /// <summary>
        /// The pieces to look for, by secret. A secret that is gone, was only lent for a while, or is too short to tell apart from
        /// ordinary text is covered and has none.
        /// </summary>
        internal async Task<Dictionary<string, CommitSecretPieces>> ReadAsync(string tenantId, IReadOnlyCollection<SecretReference> secrets, CommitSecretSearchResult result, CancellationToken token)
        {
            Dictionary<string, CommitSecretPieces> found = new Dictionary<string, CommitSecretPieces>(StringComparer.Ordinal);
            foreach (SecretReference secret in secrets)
            {
                string id = secret.SecretId ?? "";
                HashSet<string> values = DeliveredSecrets.ValuesOf(id);
                bool here = _Provider != null && _Provider.Handles(secret);
                // A value that another secret manager keeps was just handed out; asking it again for each landing is not needed.
                if (here && secret.Source != SecretSourceEnum.Leased && (secret.Source == SecretSourceEnum.Stored || values.Count == 0))
                {
                    SecretResolution resolution = await _Provider!.ResolveAsync(secret, new SecretResolutionContext { TenantId = tenantId }, token).ConfigureAwait(false);
                    if (resolution.IsAvailable && resolution.Value != null) values.Add(resolution.Value);
                    else if (resolution.State == SecretResolutionStateEnum.Failed || resolution.State == SecretResolutionStateEnum.AccessDenied || resolution.State == SecretResolutionStateEnum.ToolMissing)
                    {
                        result.Unreadable = id;
                        return found;
                    }
                }

                if (!here && values.Count == 0) continue;
                result.Covered.Add(id);
                CommitSecretPieces pieces = new CommitSecretPieces(values);
                if (!pieces.IsEmpty) found[id] = pieces;
            }

            return found;
        }

        // False when the time or the size ran out.
        private static async Task<bool> ReadCommitsAsync(CommitSecretRange range, CommitSecretScanner scanner, CancellationToken token)
        {
            ProcessStartInfo start = new ProcessStartInfo { FileName = "git", WorkingDirectory = range.Repository, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            foreach (string argument in CommitSecretScanner.GitArguments(range.Head, range.There)) start.ArgumentList.Add(argument);
            GitProcessEnvironment.Apply(start);
            using CancellationTokenSource bound = CancellationTokenSource.CreateLinkedTokenSource(token);
            bound.CancelAfter(TimeSpan.FromSeconds(range.Seconds));
            using Process process = new Process { StartInfo = start };
            try
            {
                process.Start();
            }
            catch (Win32Exception ex)
            {
                throw new InvalidOperationException("The commits in " + range.Repository + " could not be read: " + ex.Message, ex);
            }

            try
            {
                Task<string> errors = process.StandardError.ReadToEndAsync(bound.Token);
                char[] buffer = new char[65536];
                for (int read; (read = await process.StandardOutput.ReadAsync(buffer, bound.Token).ConfigureAwait(false)) > 0;)
                {
                    scanner.Append(buffer.AsSpan(0, read));
                    if (scanner.Found != null) return true;
                    if (scanner.Characters > range.MaxCharacters) return false;
                    bound.Token.ThrowIfCancellationRequested();
                }

                await process.WaitForExitAsync(bound.Token).ConfigureAwait(false);
                if (process.ExitCode != 0) throw new InvalidOperationException("The commits could not be read: " + DeliveredSecrets.Redact(await errors.ConfigureAwait(false)).Trim());
                scanner.Complete();
                return true;
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                return false;
            }
            finally
            {
                Stop(process);
            }
        }

        private static void Stop(Process process)
        {
            try
            {
                if (!process.HasExited) process.Kill(true);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is Win32Exception || ex is IOException)
            {
                // It ended by itself.
            }
        }
    }
}

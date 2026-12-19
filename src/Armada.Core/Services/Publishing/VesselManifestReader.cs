namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Reads the committed manifests of a vessel with git, on the host that has the repository (AG-8.16). A bare clone and a
    /// checkout read alike, because files come from a commit and never from a working tree. A hosted Admiral reads only over
    /// a tenant's Harbor. Thread safe.
    /// </summary>
    public class VesselManifestReader
    {
        /// <summary>
        /// Most manifests read from one repository.
        /// </summary>
        public const int MaxFiles = 500;

        private const int _TimeoutMs = 60000;
        private readonly ArmadaSettings _Settings;
        private readonly VesselHostResolver? _Hosts;
        private readonly IHostCommandExecutor _Local;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="hosts">Finds the Harbor that has a checkout, or null for the Admiral host alone.</param>
        /// <param name="local">Runs commands on the Admiral host, or null for the default.</param>
        /// <exception cref="ArgumentNullException">settings is null.</exception>
        public VesselManifestReader(ArmadaSettings settings, VesselHostResolver? hosts, IHostCommandExecutor? local = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Hosts = hosts;
            _Local = local ?? new LocalHostCommandExecutor();
        }

        /// <summary>
        /// The manifests on the vessel's default branch.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The files.</returns>
        /// <exception cref="ArgumentNullException">vessel is null.</exception>
        /// <exception cref="InvalidOperationException">No host has the repository, or git could not read it. The message says why.</exception>
        public virtual async Task<List<ManifestFile>> ReadAsync(Vessel vessel, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            foreach (string? path in _Settings.HostedMode ? Array.Empty<string?>() : new[] { vessel.WorkingDirectory, vessel.LocalPath })
            {
                if (String.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) continue;
                string? commit = await CommitAsync(_Local, path, vessel.DefaultBranch, token).ConfigureAwait(false);
                if (commit != null) return await ReadAsync(_Local, path, commit, token).ConfigureAwait(false);
            }

            VesselHostResolution? resolution = _Hosts == null ? null : await _Hosts.TryResolveAsync(vessel, null, token).ConfigureAwait(false);
            if (resolution?.Host != null && resolution.Host.IsHarbor)
            {
                string? commit = await CommitAsync(resolution.Host.Commands, resolution.Host.WorkingDirectory, vessel.DefaultBranch, token).ConfigureAwait(false);
                if (commit != null) return await ReadAsync(resolution.Host.Commands, resolution.Host.WorkingDirectory, commit, token).ConfigureAwait(false);
            }

            throw new InvalidOperationException((_Settings.HostedMode ? "No connected Harbor has the repository." : "The Admiral has no clone of the repository yet. Its first mission or release preview makes one; then scan again.") + (resolution?.Message == null ? "" : " " + resolution.Message));
        }

        private static async Task<string?> CommitAsync(IHostCommandExecutor commands, string directory, string? branch, CancellationToken token)
        {
            List<string> references = new List<string>();
            if (!String.IsNullOrWhiteSpace(branch))
            {
                references.Add("refs/heads/" + branch);
                references.Add("refs/remotes/origin/" + branch);
            }

            references.Add("HEAD");
            foreach (string reference in references)
            {
                HostCommandResult result = await GitAsync(commands, directory, token, "rev-parse", "--verify", "--quiet", reference + "^{commit}").ConfigureAwait(false);
                string commit = result.StandardOutput.Trim();
                if (result.Success && commit.Length >= 40) return commit;
            }

            return null;
        }

        private static async Task<List<ManifestFile>> ReadAsync(IHostCommandExecutor commands, string directory, string commit, CancellationToken token)
        {
            HostCommandResult listing = await GitAsync(commands, directory, token, "-c", "core.quotePath=false", "ls-tree", "-r", "-l", commit).ConfigureAwait(false);
            if (!listing.Success) throw new InvalidOperationException("git could not list the files of the repository.");
            List<ManifestFile> files = new List<ManifestFile>();
            foreach (string line in listing.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                // "mode type object size<tab>path". A path that git quotes holds a character no manifest name has.
                int tab = line.IndexOf('\t');
                string[] entry = tab < 0 ? Array.Empty<string>() : line.Substring(0, tab).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string path = tab < 0 ? "" : line.Substring(tab + 1).TrimEnd('\r');
                if (entry.Length != 4 || entry[1] != "blob" || path.StartsWith('"') || !PackageManifestParser.IsManifest(path)) continue;
                if (!Int64.TryParse(entry[3], out long size) || size > PackageManifestParser.MaxFileLength) continue;
                if (files.Count == MaxFiles) throw new InvalidOperationException("The repository has more than " + MaxFiles + " manifests.");
                HostCommandResult file = await GitAsync(commands, directory, token, "cat-file", "blob", entry[2]).ConfigureAwait(false);
                if (!file.Success) throw new InvalidOperationException("git could not read " + path + ".");
                files.Add(new ManifestFile(path, file.StandardOutput));
            }

            return files;
        }

        private static Task<HostCommandResult> GitAsync(IHostCommandExecutor commands, string directory, CancellationToken token, params string[] arguments)
        {
            return commands.RunAsync(new HostCommandRequest { Executable = "git", Arguments = arguments.ToList(), WorkingDirectory = directory, TimeoutMs = _TimeoutMs }, token);
        }
    }
}

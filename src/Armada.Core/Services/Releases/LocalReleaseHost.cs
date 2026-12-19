namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Enumeration;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Releases on the computer this code runs on. The Admiral uses it for its own releases, and a Harbor for those it was given.
    /// </summary>
    public sealed class LocalReleaseHost : IReleaseHost
    {
        private readonly string _Root;
        private readonly IHostCommandExecutor _Commands;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="root">Folder that holds one folder for each release.</param>
        /// <param name="commands">Runs commands here.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public LocalReleaseHost(string root, IHostCommandExecutor commands)
        {
            _Root = String.IsNullOrWhiteSpace(root) ? throw new ArgumentNullException(nameof(root)) : root;
            _Commands = commands ?? throw new ArgumentNullException(nameof(commands));
        }

        /// <inheritdoc />
        public string? HarborId => null;

        /// <inheritdoc />
        public bool Windows => OperatingSystem.IsWindows();

        /// <inheritdoc />
        public async Task<string> CreateDirectoryAsync(string releaseId, string folder, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(releaseId)) throw new ArgumentNullException(nameof(releaseId));
            if (String.IsNullOrWhiteSpace(folder)) throw new ArgumentNullException(nameof(folder));
            string directory = Path.Combine(_Root, HarborRepositoryLocator.SafeName(releaseId), HarborRepositoryLocator.SafeName(folder));
            await RemoveDirectoryAsync(directory, token).ConfigureAwait(false);
            Directory.CreateDirectory(directory);
            return directory;
        }

        /// <inheritdoc />
        public Task RemoveDirectoryAsync(string directory, CancellationToken token = default)
        {
            if (!Directory.Exists(directory)) return Task.CompletedTask;
            try { Directory.Delete(directory, true); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(directory, true);
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<List<string>> ListAsync(string directory, CancellationToken token = default)
        {
            return Task.FromResult(new FileSystemEnumerable<string>(directory, (ref FileSystemEntry e) => Path.GetRelativePath(directory, e.ToFullPath()).Replace('\\', '/'), new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint })
            {
                ShouldIncludePredicate = (ref FileSystemEntry e) => !e.IsDirectory,
                ShouldRecursePredicate = (ref FileSystemEntry e) => !e.FileName.SequenceEqual(".git") && !e.FileName.SequenceEqual("node_modules") && !e.FileName.SequenceEqual("obj")
            }.ToList());
        }

        /// <inheritdoc />
        public async Task<byte[]?> ReadAsync(string directory, string file, CancellationToken token = default)
        {
            string path = Path.Combine(directory, file);
            return ManagedPaths.IsStrictlyUnder(path, directory) && File.Exists(path) ? await File.ReadAllBytesAsync(path, token).ConfigureAwait(false) : null;
        }

        /// <inheritdoc />
        public async Task WriteAsync(string directory, string file, byte[] data, CancellationToken token = default)
        {
            string path = Path.Combine(directory, file);
            if (!ManagedPaths.IsStrictlyUnder(path, directory)) throw new ArgumentException(file + " is not in the directory.", nameof(file));
            await File.WriteAllBytesAsync(path, data, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<HostCommandResult> RunAsync(ReleaseHostCommand command, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(command);
            if (command.Key?.Held != null) throw new ArgumentException("The value of the key was not read on this host.", nameof(command));
            Dictionary<string, string> environment = command.Registry == null ? new Dictionary<string, string>() : PublishWorkspace.WriteHome(command.Directory, command.Registry, command.ForPush);
            foreach (KeyValuePair<string, string> variable in command.Environment ?? new Dictionary<string, string>()) environment[variable.Key] = variable.Value;
            if (command.Key?.Value != null && command.Registry != null) environment[RegistryKindRules.For(command.Registry.Kind).KeyVariable] = command.Key.Value;
            return _Commands.RunAsync(new HostCommandRequest
            {
                Executable = Windows ? "cmd.exe" : "/bin/sh", WorkingDirectory = command.Directory, TimeoutMs = command.TimeoutMs, Environment = environment,
                Arguments = new List<string> { Windows ? "/c" : "-c", command.Command }
            }, token);
        }
    }
}

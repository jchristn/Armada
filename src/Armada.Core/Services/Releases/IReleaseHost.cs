namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The computer that a release is built and published on: the Admiral's, or that of one Harbor (AG-8.22).
    /// </summary>
    public interface IReleaseHost
    {
        /// <summary>
        /// The Harbor, or null for the Admiral's own computer.
        /// </summary>
        string? HarborId { get; }

        /// <summary>
        /// Whether commands run on Windows there.
        /// </summary>
        bool Windows { get; }

        /// <summary>
        /// Make an empty directory of a release. What an earlier attempt left there is removed.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <param name="folder">Folder name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Its path on the host.</returns>
        Task<string> CreateDirectoryAsync(string releaseId, string folder, CancellationToken token = default);

        /// <summary>
        /// Remove a directory of a release.
        /// </summary>
        /// <param name="directory">Directory.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task RemoveDirectoryAsync(string directory, CancellationToken token = default);

        /// <summary>
        /// The files in a directory that can be a build's output. Dependencies and git's own files are left out.
        /// </summary>
        /// <param name="directory">Directory.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Paths in the directory, with forward slashes.</returns>
        Task<List<string>> ListAsync(string directory, CancellationToken token = default);

        /// <summary>
        /// Read a file.
        /// </summary>
        /// <param name="directory">Directory.</param>
        /// <param name="file">Path in it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Its bytes, or null when there is none.</returns>
        Task<byte[]?> ReadAsync(string directory, string file, CancellationToken token = default);

        /// <summary>
        /// Write a file.
        /// </summary>
        /// <param name="directory">Directory.</param>
        /// <param name="file">Path in it.</param>
        /// <param name="data">Bytes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task WriteAsync(string directory, string file, byte[] data, CancellationToken token = default);

        /// <summary>
        /// Run a command line.
        /// </summary>
        /// <param name="command">Command.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ReleaseBlockedException">Thrown when the key cannot be used there. The command did not run.</exception>
        Task<HostCommandResult> RunAsync(ReleaseHostCommand command, CancellationToken token = default);
    }
}

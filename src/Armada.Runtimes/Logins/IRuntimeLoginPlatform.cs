namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Armada.Core.Enums;

    /// <summary>
    /// Everything about runtime logins that differs between operating systems, behind one abstraction with an
    /// implementation per OS (<see cref="MacOsRuntimeLoginPlatform"/>, <see cref="LinuxRuntimeLoginPlatform"/>,
    /// <see cref="WindowsRuntimeLoginPlatform"/>), chosen once per host by <see cref="RuntimeLoginPlatforms.ForCurrentHost"/>.
    /// Paths are resolved only on the host that owns them: home and managed root, ~ and environment variable expansion, the
    /// host's case rules, long paths, network path rejection, symbolic link and reparse point rejection, and owner-only
    /// directories and files. Implementations are thread safe once configured.
    /// </summary>
    public interface IRuntimeLoginPlatform
    {
        /// <summary>
        /// The host's operating system.
        /// </summary>
        HostPlatformEnum Platform { get; }

        /// <summary>
        /// The host user's home directory.
        /// </summary>
        string HomeDirectory { get; }

        /// <summary>
        /// Folder under which Armada creates managed login directories: ~/.armada/logins on macOS and Linux,
        /// %USERPROFILE%\.armada\logins on Windows, unless overridden.
        /// </summary>
        string ManagedRoot { get; }

        /// <summary>
        /// How this host compares paths: case-insensitive on Windows and on default macOS volumes, ordinal on Linux.
        /// </summary>
        StringComparison PathComparison { get; }

        /// <summary>
        /// Expand a leading ~ and environment variable references ($VAR and ${VAR}; on Windows also %VAR%) using this host's
        /// home and environment. Unknown variables are left as written.
        /// </summary>
        /// <param name="path">The path as written.</param>
        /// <returns>The expanded path.</returns>
        /// <exception cref="ArgumentNullException">path is null or empty.</exception>
        string ExpandPath(string path);

        /// <summary>
        /// Resolve a login directory as written on this host into an absolute, normalized path: expand it, reject relative
        /// and (unless allowed) network paths, and trim trailing separators.
        /// </summary>
        /// <param name="path">The directory as written.</param>
        /// <returns>The absolute directory.</returns>
        /// <exception cref="ArgumentNullException">path is null or empty.</exception>
        /// <exception cref="ArgumentException">The path is relative, invalid, or a network path that is not allowed.</exception>
        string ResolveDirectory(string path);

        /// <summary>
        /// Whether two absolute paths name the same location under this host's case rules.
        /// </summary>
        /// <param name="first">First path.</param>
        /// <param name="second">Second path.</param>
        /// <returns>True when they are equal after normalization.</returns>
        bool PathsEqual(string? first, string? second);

        /// <summary>
        /// Whether a path is a network path on this host (a UNC path on Windows).
        /// </summary>
        /// <param name="path">The path.</param>
        /// <returns>True for a network path.</returns>
        bool IsNetworkPath(string? path);

        /// <summary>
        /// The form of a path to use for this process's own file I/O (on Windows a path of 260 characters or more gets the
        /// \\?\ prefix). Child process environment values keep the plain form.
        /// </summary>
        /// <param name="path">An absolute path.</param>
        /// <returns>The I/O path.</returns>
        string ToIoPath(string path);

        /// <summary>
        /// Refuse a path that traverses a symbolic link or reparse point, in the path itself or any existing ancestor (except
        /// the host's trusted system links, such as /var and /tmp on macOS).
        /// </summary>
        /// <param name="path">An absolute path.</param>
        /// <exception cref="IOException">The path traverses a link.</exception>
        void EnsureNoLinks(string path);

        /// <summary>
        /// Create a directory, and any missing parents, readable only by the current user (0700 on macOS and Linux; on
        /// Windows an ACL granting only the current user, with inheritance disabled). An existing directory keeps its access.
        /// </summary>
        /// <param name="path">An absolute directory.</param>
        /// <exception cref="IOException">The path traverses a link or cannot be created.</exception>
        /// <exception cref="UnauthorizedAccessException">The directory or its access cannot be set.</exception>
        void CreatePrivateDirectory(string path);

        /// <summary>
        /// Refuse a login directory that Armada would have to create outside the host user's home and
        /// <see cref="ManagedRoot"/> (ML-13.7). An existing directory anywhere is allowed, because the operator chose it
        /// explicitly; a missing one must resolve under the home directory or the managed root, so a typed or traversing path
        /// cannot make Armada create folders elsewhere on the host.
        /// </summary>
        /// <param name="path">An absolute directory, as resolved by <see cref="ResolveDirectory"/>.</param>
        /// <exception cref="ArgumentNullException">path is null or empty.</exception>
        /// <exception cref="ArgumentException">The directory does not exist and is outside the home directory and the managed
        /// root.</exception>
        /// <exception cref="IOException">The path traverses a link.</exception>
        void EnsureLoginDirectoryAllowed(string path);

        /// <summary>
        /// Create a login directory owner-only after <see cref="EnsureLoginDirectoryAllowed"/>; an existing directory is only
        /// checked for links.
        /// </summary>
        /// <param name="path">An absolute directory, as resolved by <see cref="ResolveDirectory"/>.</param>
        /// <exception cref="ArgumentNullException">path is null or empty.</exception>
        /// <exception cref="ArgumentException">The directory does not exist and is outside the home directory and the managed
        /// root.</exception>
        /// <exception cref="IOException">The path traverses a link or cannot be created.</exception>
        /// <exception cref="UnauthorizedAccessException">The directory or its access cannot be set.</exception>
        void CreateLoginDirectory(string path);

        /// <summary>
        /// Write UTF-8 text readable only by the current user, through a sibling temporary file that is flushed and then
        /// atomically moved over the target.
        /// </summary>
        /// <param name="path">An absolute file path.</param>
        /// <param name="contents">The text.</param>
        /// <exception cref="ArgumentNullException">contents is null.</exception>
        /// <exception cref="IOException">The path traverses a link or cannot be written.</exception>
        void WritePrivateFile(string path, string contents);

        /// <summary>
        /// Read a small private file as UTF-8 text without including its contents in any error.
        /// </summary>
        /// <param name="path">An absolute file path.</param>
        /// <param name="maxBytes">Largest size accepted.</param>
        /// <returns>The text.</returns>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        /// <exception cref="IOException">The path traverses a link.</exception>
        /// <exception cref="InvalidDataException">The file is larger than maxBytes.</exception>
        string ReadPrivateFile(string path, int maxBytes);

        /// <summary>
        /// A warning when other users can read a directory, or null when only the current user (and the system) can. Never
        /// changes the directory's access.
        /// </summary>
        /// <param name="path">An absolute directory.</param>
        /// <returns>The warning, or null.</returns>
        string? AccessWarning(string path);

        /// <summary>
        /// The environment variables that make a directory the effective home of a child process on this host (HOME on macOS
        /// and Linux; HOME and USERPROFILE on Windows).
        /// </summary>
        /// <param name="directory">The directory.</param>
        /// <returns>Variable names and values.</returns>
        Dictionary<string, string> HomeVariables(string directory);
    }
}

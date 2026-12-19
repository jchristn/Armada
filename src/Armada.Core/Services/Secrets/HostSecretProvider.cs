namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Reads a value that is already on this host: an environment variable of this process or a file (AG-8.2). Armada's own
    /// variables and files are refused, whatever the reference says. Stateless and thread safe.
    /// </summary>
    public sealed class HostSecretProvider : ISecretProvider
    {
        #region Private-Members

        private readonly IReadOnlyList<string> _Protected;
        private readonly Func<string, string?> _ReadVariable;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="protectedDirectories">Directories whose files are never read, such as Armada's data directory.</param>
        /// <param name="readVariable">Reads an environment variable. Null reads this process's.</param>
        /// <exception cref="ArgumentNullException">The directories are null.</exception>
        public HostSecretProvider(IEnumerable<string> protectedDirectories, Func<string, string?>? readVariable = null)
        {
            ArgumentNullException.ThrowIfNull(protectedDirectories);
            _Protected = protectedDirectories.Where(d => !String.IsNullOrWhiteSpace(d)).Select(PathCanonicalizer.Canonicalize).ToList();
            _ReadVariable = readVariable ?? Environment.GetEnvironmentVariable;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public bool Handles(SecretReference reference)
        {
            ArgumentNullException.ThrowIfNull(reference);
            return reference.Source == SecretSourceEnum.Host;
        }

        /// <inheritdoc />
        public async Task<SecretResolution> CheckAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            SecretResolution resolved = await ResolveAsync(reference, context, token).ConfigureAwait(false);
            return resolved.IsAvailable ? SecretResolution.Present(reference) : resolved;
        }

        /// <inheritdoc />
        public async Task<SecretResolution> ResolveAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reference);
            ArgumentNullException.ThrowIfNull(context);
            try
            {
                SecretRules.CheckReference(reference);
            }
            catch (ArgumentException ex)
            {
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, ex.Message);
            }

            string key = reference.Key!.Trim();
            if (reference.Provider == SecretProviderEnum.EnvironmentVariable)
            {
                string? value = _ReadVariable(key);
                return String.IsNullOrEmpty(value) ? SecretResolution.Unavailable(reference, SecretResolutionStateEnum.NotFound, "The variable " + key + " is not set for Armada on this host.") : SecretResolution.Resolved(reference, value);
            }

            return await ReadFileAsync(reference, key, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<bool> ReleaseAsync(SecretResolution resolution, CancellationToken token = default)
        {
            return Task.FromResult(true);
        }

        #endregion

        #region Private-Methods

        private async Task<SecretResolution> ReadFileAsync(SecretReference reference, string path, CancellationToken token)
        {
            try
            {
                // The file that is opened, after every link on the way to it.
                string real = PathCanonicalizer.Canonicalize(path);
                if (_Protected.Any(directory => IsInside(real, directory)))
                    return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.AccessDenied, "The file " + path + " is in a directory that Armada keeps for itself.");
                FileInfo file = new FileInfo(real);
                if (!file.Exists) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.NotFound, "The file " + path + " is not on this host.");
                if (file.Length > Secret.MaxValueLength) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, "The file " + path + " is larger than " + Secret.MaxValueLength + " bytes.");
                string value = (await File.ReadAllTextAsync(real, new UTF8Encoding(false), token).ConfigureAwait(false)).TrimEnd('\r', '\n');
                return value.Length == 0 ? SecretResolution.Unavailable(reference, SecretResolutionStateEnum.NotFound, "The file " + path + " is empty.") : SecretResolution.Resolved(reference, value);
            }
            catch (UnauthorizedAccessException)
            {
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.AccessDenied, "Armada may not read the file " + path + " on this host.");
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is NotSupportedException)
            {
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Failed, "The file " + path + " could not be read: " + ex.GetType().Name + ".");
            }
        }

        private static bool IsInside(string path, string directory)
        {
            StringComparison comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            return path.Equals(directory, comparison) || path.StartsWith(directory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, comparison);
        }

        #endregion
    }
}

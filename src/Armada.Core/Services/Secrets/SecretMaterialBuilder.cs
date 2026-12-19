namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Reads the values of one run and lays them out for its process (AG-8.5), on the Admiral's host and on a Harbor alike. Each
    /// value is registered with the redactor before anything else sees it. Files go to a directory that only the account can
    /// enter, outside every workspace, and leave with the run. Thread safe.
    /// </summary>
    public sealed class SecretMaterialBuilder
    {
        #region Public-Members

        /// <summary>
        /// How the directories begin. The id of the process that made one follows.
        /// </summary>
        public const string DirectoryPrefix = "armada-secrets-";

        #endregion

        #region Private-Members

        private readonly ISecretProvider? _Provider;
        private readonly string _Root;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="provider">Reads the references of this host, or null when there is no vault here: only values that were sent are delivered.</param>
        /// <param name="root">Where the directories are made, or null for the account's temporary directory.</param>
        public SecretMaterialBuilder(ISecretProvider? provider, string? root = null)
        {
            _Provider = provider;
            _Root = String.IsNullOrWhiteSpace(root) ? Path.GetTempPath() : root;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the values of deliveries and lay them out for a process of this host.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="runId">The run the redactor watches them for.</param>
        /// <param name="deliveries">The deliveries.</param>
        /// <param name="sent">Values that came with the launch, by grant, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the process is handed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null or empty.</exception>
        public async Task<SecretRunMaterial> BuildAsync(string tenantId, string runId, IReadOnlyList<SecretDelivery> deliveries, IReadOnlyDictionary<string, string>? sent, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(runId)) throw new ArgumentNullException(nameof(runId));
            ArgumentNullException.ThrowIfNull(deliveries);
            SecretReading reading = new SecretReading(_Provider, tenantId, runId);
            Dictionary<string, string> environment = new Dictionary<string, string>(StringComparer.Ordinal);
            List<ToolServerSecret> servers = new List<ToolServerSecret>();
            List<SecretDelivery> delivered = new List<SecretDelivery>();
            string? directory = null;
            try
            {
                foreach (SecretDelivery delivery in deliveries.Where(d => d.Mode != SecretDeliveryModeEnum.Brokered && !String.IsNullOrEmpty(d.VariableName)))
                {
                    string? value = sent != null && sent.TryGetValue(delivery.GrantId, out string? came) ? reading.Accept(delivery, came) : await reading.ReadAsync(delivery, token).ConfigureAwait(false);
                    if (value == null) continue;
                    if (delivery.ToolServerId != null)
                    {
                        servers.Add(new ToolServerSecret { ToolServerId = delivery.ToolServerId, Name = delivery.VariableName!, IsHeader = delivery.IsHeader, Value = value });
                    }
                    else if (delivery.Mode == SecretDeliveryModeEnum.File)
                    {
                        directory ??= CreateDirectory();
                        environment[delivery.VariableName!] = await WriteFileAsync(directory, delivery, value, token).ConfigureAwait(false);
                    }
                    else
                    {
                        environment[delivery.VariableName!] = value;
                    }

                    delivered.Add(delivery);
                }
            }
            catch
            {
                await EndAsync(reading, directory).ConfigureAwait(false);
                throw;
            }

            return new SecretRunMaterial(environment, servers, delivered, reading.Failed, directory, () => EndAsync(reading, directory));
        }

        /// <summary>
        /// Read what this host holds of deliveries that go to a Harbor, and name what the Harbor reads itself.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="runId">The run the redactor watches them for.</param>
        /// <param name="deliveries">The deliveries.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the launch carries, in <see cref="SecretRunMaterial.ForHarbor"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null or empty.</exception>
        public async Task<SecretRunMaterial> BuildForHarborAsync(string tenantId, string runId, IReadOnlyList<SecretDelivery> deliveries, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(runId)) throw new ArgumentNullException(nameof(runId));
            ArgumentNullException.ThrowIfNull(deliveries);
            SecretReading reading = new SecretReading(_Provider, tenantId, runId);
            List<HarborSecret> secrets = new List<HarborSecret>();
            List<SecretDelivery> delivered = new List<SecretDelivery>();
            try
            {
                foreach (SecretDelivery delivery in deliveries.Where(d => d.Mode != SecretDeliveryModeEnum.Brokered && !String.IsNullOrEmpty(d.VariableName)))
                {
                    string? value = null;
                    if (delivery.FromAdmiral)
                    {
                        value = await reading.ReadAsync(delivery, token).ConfigureAwait(false);
                        if (value == null) continue;
                    }

                    secrets.Add(new HarborSecret
                    {
                        GrantId = delivery.GrantId, TenantId = tenantId, RunId = runId, Name = delivery.SecretName, Mode = delivery.Mode, VariableName = delivery.VariableName!, FileName = delivery.FileName,
                        Reference = delivery.FromAdmiral ? null : delivery.Reference, Value = value, ToolServerId = delivery.ToolServerId, IsHeader = delivery.IsHeader
                    });
                    delivered.Add(delivery);
                }
            }
            catch
            {
                await EndAsync(reading, null).ConfigureAwait(false);
                throw;
            }

            return new SecretRunMaterial(new Dictionary<string, string>(), Array.Empty<ToolServerSecret>(), delivered, reading.Failed, null, () => EndAsync(reading, null)) { ForHarbor = secrets };
        }

        /// <summary>
        /// On a Harbor: lay out the secrets a launch or a command carried, reading those that this host holds.
        /// </summary>
        /// <param name="secrets">What the Admiral sent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the process is handed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when secrets is null.</exception>
        /// <exception cref="ArgumentException">Thrown when secrets is empty.</exception>
        public Task<SecretRunMaterial> ReceiveAsync(IReadOnlyList<HarborSecret> secrets, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secrets);
            if (secrets.Count == 0) throw new ArgumentException("The launch carried no secrets.", nameof(secrets));
            Dictionary<string, string> sent = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (HarborSecret secret in secrets.Where(s => s.Value != null)) sent[secret.GrantId] = secret.Value!;
            return BuildAsync(secrets[0].TenantId, secrets[0].RunId, secrets.Select(s => s.ToDelivery()).ToList(), sent, token);
        }

        /// <summary>
        /// Remove the directories that a process left when it was killed. A directory whose process still runs is kept.
        /// </summary>
        /// <returns>How many were removed.</returns>
        public int Sweep()
        {
            int removed = 0;
            IEnumerable<string> found;
            try
            {
                found = Directory.GetDirectories(_Root, DirectoryPrefix + "*");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return 0;
            }

            foreach (string directory in found)
            {
                string owner = Path.GetFileName(directory).Substring(DirectoryPrefix.Length).Split('-')[0];
                if (!Int32.TryParse(owner, out int processId) || IsRunning(processId)) continue;
                if (Remove(directory)) removed++;
            }

            return removed;
        }

        #endregion

        #region Private-Methods

        private string CreateDirectory()
        {
            Directory.CreateDirectory(_Root);
            string directory = Path.Combine(_Root, DirectoryPrefix + Environment.ProcessId + "-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant());
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(directory);
            else Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            return directory;
        }

        // Each file has a directory of its own, so two grants may use the same file name.
        private static async Task<string> WriteFileAsync(string directory, SecretDelivery delivery, string value, CancellationToken token)
        {
            string name = delivery.FileName ?? delivery.SecretName;
            if (!Secret.IsValidName(name) || name.Trim('.').Length == 0) throw new ArgumentException("The file name of grant " + delivery.GrantId + " is not valid.");
            string folder = Path.Combine(directory, delivery.GrantId);
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(folder);
            else Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            string path = Path.Combine(folder, name);
            FileStreamOptions options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            FileStream stream = new FileStream(path, options);
            await using (stream.ConfigureAwait(false)) await stream.WriteAsync(Encoding.UTF8.GetBytes(value), token).ConfigureAwait(false);
            return path;
        }

        private static async Task EndAsync(SecretReading reading, string? directory)
        {
            if (directory != null) Remove(directory);
            await reading.EndAsync().ConfigureAwait(false);
        }

        private static bool Remove(string directory)
        {
            try
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // A file that is still open on Windows: the next start removes it.
                return false;
            }
        }

        private static bool IsRunning(int processId)
        {
            try
            {
                using System.Diagnostics.Process process = System.Diagnostics.Process.GetProcessById(processId);
                return !process.HasExited;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                return false;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return true;
            }
        }

        #endregion
    }
}

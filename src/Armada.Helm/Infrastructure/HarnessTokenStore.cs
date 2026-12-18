namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Security;
    using Armada.Tui.Services.Credentials;

    /// <summary>
    /// Keeps one harness token for each Admiral in the credential store the CLI and armada tui share (the OS keychain, or a file
    /// only this account can read). <c>armada mcp install</c> writes it and <c>armada mcp stdio</c> reads it.
    /// </summary>
    public sealed class HarnessTokenStore
    {
        private readonly ICredentialStore _Store;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="store">Credential store.</param>
        /// <exception cref="ArgumentNullException">store is null.</exception>
        public HarnessTokenStore(ICredentialStore store)
        {
            _Store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>
        /// The store this account uses.
        /// </summary>
        /// <returns>The store.</returns>
        public static HarnessTokenStore CreateDefault()
        {
            return new HarnessTokenStore(CredentialStoreFactory.Create());
        }

        /// <summary>
        /// Read the token of an Admiral.
        /// </summary>
        /// <param name="baseUrl">Base URL of the Admiral.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record, or null when there is none.</returns>
        /// <exception cref="ArgumentNullException">baseUrl is null or empty.</exception>
        public async Task<HarnessTokenRecord?> ReadAsync(string baseUrl, CancellationToken token = default)
        {
            string? stored = await _Store.GetAsync(Key(baseUrl), token).ConfigureAwait(false);
            if (String.IsNullOrWhiteSpace(stored)) return null;
            try
            {
                HarnessTokenRecord? record = JsonSerializer.Deserialize<HarnessTokenRecord>(stored);
                return record == null || String.IsNullOrWhiteSpace(record.Token) ? null : record;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Keep the token of an Admiral.
        /// </summary>
        /// <param name="baseUrl">Base URL of the Admiral.</param>
        /// <param name="record">Record.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The name of the store.</returns>
        /// <exception cref="ArgumentNullException">An argument is null or empty.</exception>
        /// <exception cref="AdmiralTargetException">The store refused.</exception>
        public async Task<string> SaveAsync(string baseUrl, HarnessTokenRecord record, CancellationToken token = default)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (!await _Store.SetAsync(Key(baseUrl), JsonSerializer.Serialize(record), token).ConfigureAwait(false))
                throw new AdmiralTargetException(AdmiralTargetErrorEnum.Unauthorized, "Could not store the harness token in the " + _Store.Name + " credential store.");
            return _Store.Name;
        }

        /// <summary>
        /// Forget the token of an Admiral.
        /// </summary>
        /// <param name="baseUrl">Base URL of the Admiral.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">baseUrl is null or empty.</exception>
        public async Task ForgetAsync(string baseUrl, CancellationToken token = default)
        {
            await _Store.DeleteAsync(Key(baseUrl), token).ConfigureAwait(false);
        }

        private static string Key(string baseUrl)
        {
            if (String.IsNullOrWhiteSpace(baseUrl)) throw new ArgumentNullException(nameof(baseUrl));
            return "harness:" + baseUrl.Trim().TrimEnd('/').ToLowerInvariant();
        }
    }
}

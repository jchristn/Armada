namespace Test.Shared.Suites.A2A
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Voltaic.A2A;

    /// <summary>
    /// The published key set of another in-process Admiral, read over plain http. Armada itself takes a key set only over
    /// https, which a test on loopback does not have; what is checked with the keys is the same.
    /// </summary>
    internal sealed class FetchedCardKeys : IA2ACardKeyResolver
    {
        private readonly string _KeySetUrl;

        internal FetchedCardKeys(string keySetUrl)
        {
            _KeySetUrl = keySetUrl ?? throw new ArgumentNullException(nameof(keySetUrl));
        }

        /// <inheritdoc />
        public async Task<A2AJsonWebKey?> ResolveAsync(A2ACardKeyRequest request, CancellationToken token = default)
        {
            using HttpClient http = new HttpClient();
            string json = await http.GetStringAsync(_KeySetUrl, token).ConfigureAwait(false);
            A2ATrustedCardKeys keys = new A2ATrustedCardKeys(A2AJsonWebKeySet.Parse(json).Keys.ToArray());
            return await keys.ResolveAsync(request, token).ConfigureAwait(false);
        }
    }
}

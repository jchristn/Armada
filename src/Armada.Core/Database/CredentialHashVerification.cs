namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Proof that <c>credentials.bearer_token</c> may go (AG-2.6): every credential is found by the hash of the value the
    /// column holds, except the retired default token, which is found by nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class CredentialHashVerification : ISchemaVerification
    {
        /// <summary>
        /// The one instance.
        /// </summary>
        internal static readonly CredentialHashVerification Instance = new CredentialHashVerification();

        /// <inheritdoc />
        public string Name => "stored tokens against their hashes";

        private CredentialHashVerification()
        {
        }

        /// <inheritdoc />
        public async Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!await context.ColumnExistsAsync("credentials", "bearer_token", token).ConfigureAwait(false)) return new List<string>();
            List<string?> problems = await context.QueryAsync("SELECT id, bearer_token, token_hash, encrypted_token FROM credentials", reader =>
            {
                string id = reader.GetString(0);
                string value = reader.GetString(1);
                if (reader.IsDBNull(2)) return "credential " + id + " has no hash";
                bool matches = String.Equals(reader.GetString(2), CredentialTokens.Hash(value), StringComparison.Ordinal);
                if (String.Equals(value, Constants.DefaultBearerToken, StringComparison.Ordinal)) return matches ? "credential " + id + " still answers to the default token" : null;
                if (!matches) return "the hash of credential " + id + " is not the hash of its token";
                return reader.IsDBNull(3) ? "credential " + id + " has no encrypted copy" : null;
            }, token).ConfigureAwait(false);
            return problems.Where(problem => problem != null).Select(problem => problem!).ToList();
        }
    }
}

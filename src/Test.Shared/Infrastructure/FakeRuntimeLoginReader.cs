namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>In-memory runtime login records for usage capture tests. Thread safe.</summary>
    public sealed class FakeRuntimeLoginReader : IRuntimeLoginReader
    {
        /// <summary>Logins by id.</summary>
        public ConcurrentDictionary<string, RuntimeLogin> Logins { get; } = new ConcurrentDictionary<string, RuntimeLogin>(StringComparer.Ordinal);

        /// <summary>Add a login.</summary>
        /// <param name="login">Login.</param>
        /// <returns>The login.</returns>
        public RuntimeLogin Add(RuntimeLogin login)
        {
            Logins[login.Id] = login;
            return login;
        }

        /// <inheritdoc />
        public Task<RuntimeLogin?> ReadAsync(string tenantId, string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            return Task.FromResult(Logins.TryGetValue(loginId, out RuntimeLogin? login) && String.Equals(login.TenantId, tenantId, StringComparison.Ordinal) ? login : null);
        }
    }
}

namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Elevations in memory, one for each session. The value is separate from the session, so a process that can read a
    /// stored session cannot use an elevation its person obtained. Thread safe.
    /// </summary>
    public sealed class ElevationService : IElevationService
    {
        #region Public-Members

        /// <summary>
        /// Header a client sends its elevation in.
        /// </summary>
        public const string HeaderName = "X-Armada-Elevation";

        #endregion

        #region Private-Members

        private const int _SweepAt = 1024;
        private readonly AccessSettings _Settings;
        private readonly Func<DateTime> _Clock;
        private readonly object _Lock = new object();
        private readonly Dictionary<string, ElevationEntry> _Entries = new Dictionary<string, ElevationEntry>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">How long an elevation lasts.</param>
        /// <param name="clock">UTC clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is null.</exception>
        public ElevationService(AccessSettings settings, Func<DateTime>? clock = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Clock = clock ?? (() => DateTime.UtcNow);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public ElevationResult Issue(string credentialId)
        {
            if (String.IsNullOrEmpty(credentialId)) throw new ArgumentNullException(nameof(credentialId));
            string value = CredentialTokens.CreateElevation();
            int minutes = _Settings.ElevationMinutes;
            DateTime now = _Clock();
            DateTime expires = now.AddMinutes(minutes);
            lock (_Lock)
            {
                if (_Entries.Count >= _SweepAt)
                {
                    foreach (string ended in _Entries.Where(entry => entry.Value.ExpiresUtc <= now).Select(entry => entry.Key).ToList()) _Entries.Remove(ended);
                }

                _Entries[credentialId] = new ElevationEntry { Hash = CredentialTokens.Hash(value), ExpiresUtc = expires };
            }

            return new ElevationResult { Elevation = value, ExpiresUtc = expires, Minutes = minutes };
        }

        /// <inheritdoc />
        public void Apply(AuthContext caller, string? elevation)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            caller.ElevatedUntilUtc = null;
            if (!caller.IsAuthenticated || caller.CredentialKind != CredentialKindEnum.Session || String.IsNullOrEmpty(caller.CredentialId) || String.IsNullOrWhiteSpace(elevation)) return;
            byte[] presented = Encoding.ASCII.GetBytes(CredentialTokens.Hash(elevation.Trim()));
            lock (_Lock)
            {
                if (!_Entries.TryGetValue(caller.CredentialId, out ElevationEntry? entry)) return;
                if (entry.ExpiresUtc <= _Clock())
                {
                    _Entries.Remove(caller.CredentialId);
                    return;
                }

                if (CryptographicOperations.FixedTimeEquals(presented, Encoding.ASCII.GetBytes(entry.Hash))) caller.ElevatedUntilUtc = entry.ExpiresUtc;
            }
        }

        /// <inheritdoc />
        public ActRefusal? Check(AuthContext caller, bool fromAnyClient)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (!caller.IsAuthenticated || caller.CredentialKind != CredentialKindEnum.Session || String.IsNullOrEmpty(caller.CredentialId))
                return new ActRefusal(ActRefusal.PersonOnly, "Only a signed-in person can do this. No token can.");
            if (!fromAnyClient && !CallerKinds.KeepsSessionOnDisk(caller.CredentialClient)) return null;

            DateTime now = _Clock();
            lock (_Lock)
            {
                if (caller.ElevatedUntilUtc != null && _Entries.TryGetValue(caller.CredentialId, out ElevationEntry? entry) && entry.ExpiresUtc > now)
                {
                    entry.ExpiresUtc = now.AddMinutes(_Settings.ElevationMinutes);
                    caller.ElevatedUntilUtc = entry.ExpiresUtc;
                    return null;
                }
            }

            return new ActRefusal(ActRefusal.ElevationRequired, "This needs fresh proof that you are present. Enter your password again (POST /api/v1/account/elevate) and retry.");
        }

        /// <inheritdoc />
        public void End(string credentialId)
        {
            if (String.IsNullOrEmpty(credentialId)) return;
            lock (_Lock)
            {
                _Entries.Remove(credentialId);
            }
        }

        #endregion
    }
}

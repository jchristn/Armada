namespace Armada.Server.Hosting
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;

    /// <summary>
    /// The Admiral server's <see cref="ICaptainLoginVerifier"/> (UT-01, R17-3.1): a bound captain's login is re-checked at
    /// once by the runtime login verification service (resolved on each call, as it is built after the Admiral); a captain on the host default login cannot be checked.
    /// Thread safety: every member is safe to call from any thread.
    /// </summary>
    internal sealed class ServerCaptainLoginVerifier : ICaptainLoginVerifier
    {
        #region Private-Members

        private readonly Func<RuntimeLoginVerificationService?> _Verification;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="verification">Resolves the runtime login verification service.</param>
        /// <exception cref="ArgumentNullException">Thrown when verification is null.</exception>
        internal ServerCaptainLoginVerifier(Func<RuntimeLoginVerificationService?> verification)
        {
            _Verification = verification ?? throw new ArgumentNullException(nameof(verification));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task<RuntimeLogin?> VerifyCaptainLoginAsync(Captain captain, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(captain);
            RuntimeLoginVerificationService? verification = _Verification();
            if (String.IsNullOrEmpty(captain.LoginId) || verification == null) return Task.FromResult<RuntimeLogin?>(null);
            return verification.VerifyNowAsync(captain.LoginId, token);
        }

        #endregion
    }
}

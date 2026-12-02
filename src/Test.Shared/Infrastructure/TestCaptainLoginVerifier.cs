namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Hosting;

    /// <summary>
    /// A settable <see cref="ICaptainLoginVerifier"/> for tests (R17-3.1). With <see cref="Verify"/> unset the login
    /// cannot be checked (null).
    /// </summary>
    public sealed class TestCaptainLoginVerifier : ICaptainLoginVerifier
    {
        #region Public-Members

        /// <summary>Returns the login after the probe, or null; null for "cannot be checked".</summary>
        public Func<Captain, CancellationToken, Task<RuntimeLogin?>>? Verify { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task<RuntimeLogin?> VerifyCaptainLoginAsync(Captain captain, CancellationToken token = default)
            => Verify?.Invoke(captain, token) ?? Task.FromResult<RuntimeLogin?>(null);

        #endregion
    }
}

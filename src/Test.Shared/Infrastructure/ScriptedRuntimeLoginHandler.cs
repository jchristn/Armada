namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Services;

    /// <summary>
    /// A login host whose probe answers are scripted per login, for verification tests that need no CLI. Requests other
    /// than probes are answered Unsupported. Thread safe.
    /// </summary>
    public sealed class ScriptedRuntimeLoginHandler : IHarborRuntimeLoginHandler
    {
        #region Public-Members

        /// <summary>
        /// Probe answers by login id; a login without an entry probes as <see cref="DefaultResult"/>.
        /// </summary>
        public ConcurrentDictionary<string, HarborRuntimeLoginProbeResult> Results { get; } = new ConcurrentDictionary<string, HarborRuntimeLoginProbeResult>(StringComparer.Ordinal);

        /// <summary>
        /// Answer for logins without an entry. Default SignedIn.
        /// </summary>
        public HarborRuntimeLoginProbeResult DefaultResult { get; set; } = new HarborRuntimeLoginProbeResult { Success = true, Status = RuntimeLoginStatusEnum.SignedIn };

        /// <summary>
        /// Number of probes answered.
        /// </summary>
        public int Probes => Volatile.Read(ref _Probes);

        #endregion

        #region Private-Members

        private int _Probes = 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Script a login's next probes.
        /// </summary>
        /// <param name="loginId">Login.</param>
        /// <param name="status">Status.</param>
        /// <param name="email">Account email, or null.</param>
        /// <param name="expiresUtc">Expiry, or null.</param>
        public void Set(string loginId, RuntimeLoginStatusEnum status, string? email = null, DateTime? expiresUtc = null)
        {
            Results[loginId] = new HarborRuntimeLoginProbeResult { Success = true, Status = status, AccountEmail = email, LoginExpiresUtc = expiresUtc, StatusDetail = "scripted " + status };
        }

        /// <inheritdoc />
        public Task<HarborRuntimeLoginReply> HandleAsync(HarborRuntimeLoginRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            token.ThrowIfCancellationRequested();
            if (request is HarborRuntimeLoginProbeRequest probe)
            {
                Interlocked.Increment(ref _Probes);
                HarborRuntimeLoginProbeResult template = probe.LoginId != null && Results.TryGetValue(probe.LoginId, out HarborRuntimeLoginProbeResult? scripted) ? scripted : DefaultResult;
                HarborRuntimeLoginProbeResult answer = new HarborRuntimeLoginProbeResult
                {
                    RequestId = probe.RequestId,
                    Success = template.Success,
                    ErrorKind = template.ErrorKind,
                    Error = template.Error,
                    Status = template.Status,
                    StatusDetail = template.StatusDetail,
                    AccountEmail = template.AccountEmail,
                    AccountPlan = template.AccountPlan,
                    LoginExpiresUtc = template.LoginExpiresUtc,
                    HostPlatform = HostPlatformEnum.Linux
                };
                return Task.FromResult<HarborRuntimeLoginReply>(answer);
            }

            HarborRuntimeLoginReply reply = request.CreateReply();
            reply.Fail(RuntimeLoginHostErrorEnum.Unsupported, "scripted host answers probes only");
            return Task.FromResult(reply);
        }

        #endregion
    }
}

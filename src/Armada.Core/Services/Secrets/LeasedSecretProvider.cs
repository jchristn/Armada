namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Mints a credential for one run (AG-8.2), by running a program on this host or by trading a credential of this host at a
    /// token endpoint (RFC 8693). One that would live longer than an hour is revoked and refused. Releasing it revokes it where
    /// the reference says how. Stateless and thread safe.
    /// </summary>
    public sealed class LeasedSecretProvider : ISecretProvider
    {
        #region Public-Members

        /// <summary>
        /// How long the program or the token endpoint may take, in milliseconds.
        /// </summary>
        public int TimeoutMs { get; set; } = 30000;

        #endregion

        #region Private-Members

        private const int _MaxAnswerLength = 262144;
        private static readonly TimeSpan _ClockDifference = TimeSpan.FromMinutes(2);
        private readonly ISecretProvider _Subjects;
        private readonly Func<string?, HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _Send;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="subjects">Reads the host's own credential that a token exchange trades in.</param>
        /// <param name="send">Sends a request for a tenant. It must not follow a redirect of a POST, which carries a credential.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public LeasedSecretProvider(ISecretProvider subjects, Func<string?, HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        {
            _Subjects = subjects ?? throw new ArgumentNullException(nameof(subjects));
            _Send = send ?? throw new ArgumentNullException(nameof(send));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public bool Handles(SecretReference reference)
        {
            ArgumentNullException.ThrowIfNull(reference);
            return reference.Source == SecretSourceEnum.Leased;
        }

        /// <inheritdoc />
        public async Task<SecretResolution> CheckAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            SecretResolution? invalid = Invalid(reference, context);
            if (invalid != null) return invalid;
            // Nothing is minted to find out: the program is there, or the credential to trade in is.
            if (reference.Provider == SecretProviderEnum.LeaseCommand)
                return File.Exists(reference.Key) ? SecretResolution.Present(reference) : NoProgram(reference);
            SecretResolution subject = await _Subjects.CheckAsync(Subject(reference), context, token).ConfigureAwait(false);
            return subject.IsAvailable ? SecretResolution.Present(reference) : SecretResolution.Unavailable(reference, subject.State, subject.Message ?? "The credential to trade in is missing.");
        }

        /// <inheritdoc />
        public async Task<SecretResolution> ResolveAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            SecretResolution? invalid = Invalid(reference, context);
            if (invalid != null) return invalid;
            SecretResolution minted = reference.Provider == SecretProviderEnum.LeaseCommand
                ? await RunAsync(reference, token).ConfigureAwait(false)
                : await ExchangeAsync(reference, context, token).ConfigureAwait(false);
            minted.TenantId = context.TenantId;
            if (!minted.IsAvailable || minted.ExpiresUtc <= DateTime.UtcNow.AddSeconds(SecretLeaseOptions.MaxLifetimeSeconds) + _ClockDifference) return minted;
            bool revoked = await ReleaseAsync(minted, CancellationToken.None).ConfigureAwait(false);
            return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, "The credential would live longer than an hour, so it was not used"
                + (revoked ? " and was revoked." : ". It could not be revoked: do that at its issuer.") + " Ask the issuer for a shorter life.");
        }

        /// <inheritdoc />
        public async Task<bool> ReleaseAsync(SecretResolution resolution, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(resolution);
            SecretLeaseOptions? lease = resolution.Reference.Lease;
            if (resolution.Value == null || lease == null) return true;
            if (!String.IsNullOrWhiteSpace(lease.RevokeCommand))
                return (await SecretCommand.RunAsync(lease.RevokeCommand.Trim(), lease.RevokeArguments ?? new List<string>(), resolution.Value, TimeoutMs, token).ConfigureAwait(false)).ExitCode == 0;
            if (String.IsNullOrWhiteSpace(lease.RevocationUrl)) return false;
            Dictionary<string, string> form = new Dictionary<string, string> { ["token"] = resolution.Value, ["token_type_hint"] = "access_token" };
            try
            {
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, lease.RevocationUrl.Trim()) { Content = new FormUrlEncodedContent(form) };
                using CancellationTokenSource limit = Limit(token);
                using HttpResponseMessage response = await _Send(resolution.TenantId, request, limit.Token).ConfigureAwait(false);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex) when (IsTransport(ex, token))
            {
                return false;
            }
        }

        #endregion

        #region Private-Methods

        private static SecretResolution? Invalid(SecretReference reference, SecretResolutionContext context)
        {
            ArgumentNullException.ThrowIfNull(reference);
            ArgumentNullException.ThrowIfNull(context);
            try
            {
                SecretRules.CheckReference(reference);
                return null;
            }
            catch (ArgumentException ex)
            {
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, ex.Message);
            }
        }

        private static SecretResolution NoProgram(SecretReference reference)
        {
            return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.ToolMissing, "The program " + reference.Key + " is not on this host.");
        }

        private static SecretReference Subject(SecretReference reference)
        {
            return new SecretReference { Provider = reference.Lease!.SubjectProvider, Key = reference.Lease.SubjectKey };
        }

        private async Task<SecretResolution> RunAsync(SecretReference reference, CancellationToken token)
        {
            string program = reference.Key!.Trim();
            if (!File.Exists(program)) return NoProgram(reference);
            SecretLeaseOptions lease = reference.Lease ?? new SecretLeaseOptions();
            ProcessResult result = await SecretCommand.RunAsync(program, lease.Arguments ?? new List<string>(), null, TimeoutMs, token).ConfigureAwait(false);
            if (result.ExitCode != 0) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Failed, program + " minted no credential (exit code " + result.ExitCode + "). Run it on this host to see why.");
            return Read(reference, lease, result.StdOut.Trim(), program, true);
        }

        private async Task<SecretResolution> ExchangeAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token)
        {
            SecretLeaseOptions lease = reference.Lease!;
            SecretResolution subject = await _Subjects.ResolveAsync(Subject(reference), context, token).ConfigureAwait(false);
            if (subject.Value == null) return SecretResolution.Unavailable(reference, subject.State, subject.Message ?? "The credential to trade in is missing.");
            Dictionary<string, string> form = new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:token-exchange",
                ["subject_token"] = subject.Value,
                ["subject_token_type"] = "urn:ietf:params:oauth:token-type:" + (subject.Value.Split('.').Length == 3 ? "jwt" : "access_token")
            };
            if (!String.IsNullOrWhiteSpace(lease.Audience)) form["audience"] = lease.Audience.Trim();
            if (!String.IsNullOrWhiteSpace(lease.Scope)) form["scope"] = lease.Scope.Trim();
            Uri url = new Uri(reference.Key!.Trim());
            try
            {
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(form) };
                using CancellationTokenSource limit = Limit(token);
                using HttpResponseMessage response = await _Send(context.TenantId, request, limit.Token).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                    return SecretResolution.Unavailable(reference, (int)response.StatusCode == 401 || (int)response.StatusCode == 403 ? SecretResolutionStateEnum.AccessDenied : SecretResolutionStateEnum.Failed, url.Host + " refused the exchange with status " + (int)response.StatusCode + ".");
                if (response.Content.Headers.ContentLength > _MaxAnswerLength) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, url.Host + " answered with more than a token.");
                await response.Content.LoadIntoBufferAsync(_MaxAnswerLength, limit.Token).ConfigureAwait(false);
                return Read(reference, lease, await response.Content.ReadAsStringAsync(limit.Token).ConfigureAwait(false), url.Host, false);
            }
            catch (OutboundUrlRefusedException ex)
            {
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.AccessDenied, ex.Message);
            }
            catch (Exception ex) when (IsTransport(ex, token))
            {
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Failed, url.Host + " did not answer the exchange.");
            }
        }

        private static SecretResolution Read(SecretReference reference, SecretLeaseOptions lease, string answer, string issuer, bool acceptText)
        {
            DateTime now = DateTime.UtcNow;
            string? credential = null;
            DateTime? expires = null;
            if (answer.StartsWith('{'))
            {
                try
                {
                    LeaseAnswer? parsed = JsonSerializer.Deserialize<LeaseAnswer>(answer);
                    credential = parsed?.Credential;
                    expires = parsed?.ExpiryFrom(now);
                }
                catch (JsonException)
                {
                    credential = null;
                }
            }
            else if (acceptText)
            {
                credential = answer;
            }

            if (String.IsNullOrEmpty(credential)) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, issuer + " answered without a credential. It prints the credential alone, or JSON with value, token or access_token.");
            if (credential.Length > Secret.MaxValueLength) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, issuer + " answered with more than a credential.");
            return SecretResolution.Resolved(reference, credential, expires ?? now.AddSeconds(lease.LifetimeSeconds));
        }

        private CancellationTokenSource Limit(CancellationToken token)
        {
            CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeoutMs);
            return limit;
        }

        private static bool IsTransport(Exception ex, CancellationToken token)
        {
            return ex is HttpRequestException || ex is OutboundUrlRefusedException || (ex is OperationCanceledException && !token.IsCancellationRequested);
        }

        #endregion
    }
}

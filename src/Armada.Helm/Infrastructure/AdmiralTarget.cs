namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Net;
    using System.Net.Http.Headers;
    using Armada.Core.Services;

    /// <summary>
    /// The Admiral a CLI command talks to, and the credential it sends. Never print <see cref="Token"/>;
    /// use <see cref="Describe"/> for messages.
    /// </summary>
    public class AdmiralTarget
    {
        #region Public-Members

        /// <summary>
        /// Admiral base URL without a trailing slash, for example <c>http://127.0.0.1:7890</c>.
        /// </summary>
        public string BaseUrl { get; }

        /// <summary>
        /// Where the target came from.
        /// </summary>
        public AdmiralTargetSourceEnum Source { get; }

        /// <summary>
        /// The exact origin for messages: <c>--server</c>, <c>--profile</c>, the environment variable name, or null.
        /// </summary>
        public string? SourceDetail { get; set; } = null;

        /// <summary>
        /// Profile name when the target or its credential came from a saved profile, else null.
        /// </summary>
        public string? ProfileName { get; }

        /// <summary>
        /// True when the target is this machine's Admiral (the local default, or a loopback URL on the local
        /// admiralPort). Only a local target may run local-only commands.
        /// </summary>
        public bool IsLocal { get; }

        /// <summary>
        /// True when a command may start the embedded server because this target does not answer: nobody named a server, or
        /// the local Admiral was asked for by name. A URL from a flag, the environment or a profile is never replaced by
        /// an Admiral of the CLI's own, also when it is the address of this machine's Admiral.
        /// </summary>
        public bool MayStartServer { get; set; } = false;

        /// <summary>
        /// Bearer token or session token to send, or null.
        /// </summary>
        public string? Token { get; }

        /// <summary>
        /// Where in the credential store the session or token of this target is kept, or null when the target has no
        /// profile (a bare <c>--server</c> URL).
        /// </summary>
        public string? CredentialKey { get; }

        /// <summary>
        /// Where the credential came from.
        /// </summary>
        public AdmiralCredentialSourceEnum CredentialSource { get; }

        /// <summary>
        /// True when a credential is sent.
        /// </summary>
        public bool HasCredential
        {
            get { return !String.IsNullOrEmpty(Token); }
        }

        /// <summary>
        /// True when a credential would travel over plain HTTP to a host that is not loopback.
        /// </summary>
        public bool SendsCredentialInsecurely
        {
            get
            {
                if (!HasCredential) return false;
                if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out Uri? uri)) return false;
                return uri.Scheme == Uri.UriSchemeHttp && !IsLoopbackHost(uri.Host);
            }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="baseUrl">Base URL.</param>
        /// <param name="source">Source.</param>
        /// <param name="profileName">Profile name, or null.</param>
        /// <param name="isLocal">True for this machine's Admiral.</param>
        /// <param name="token">Token, or null.</param>
        /// <param name="credentialKey">Key in the credential store, or null.</param>
        /// <param name="credentialSource">Credential source.</param>
        public AdmiralTarget(string baseUrl, AdmiralTargetSourceEnum source, string? profileName, bool isLocal, string? token, string? credentialKey, AdmiralCredentialSourceEnum credentialSource)
        {
            if (String.IsNullOrWhiteSpace(baseUrl)) throw new ArgumentNullException(nameof(baseUrl));
            BaseUrl = baseUrl.Trim().TrimEnd('/');
            Source = source;
            ProfileName = String.IsNullOrWhiteSpace(profileName) ? null : profileName;
            IsLocal = isLocal;
            Token = String.IsNullOrWhiteSpace(token) ? null : token.Trim();
            CredentialKey = String.IsNullOrWhiteSpace(credentialKey) ? null : credentialKey;
            CredentialSource = credentialSource;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// A one-line description for messages, for example <c>profile 'prod' (https://armada.example.com)</c>. Never
        /// includes a credential.
        /// </summary>
        /// <returns>Description.</returns>
        public string Describe()
        {
            switch (Source)
            {
                case AdmiralTargetSourceEnum.Flag:
                    if (String.Equals(SourceDetail, "--profile", StringComparison.Ordinal))
                        return IsLocal && ProfileName == null ? "the local Admiral (" + BaseUrl + ", from --profile)" : "profile '" + ProfileName + "' (" + BaseUrl + ", from --profile)";
                    return BaseUrl + " (from --server)";
                case AdmiralTargetSourceEnum.Environment:
                    return BaseUrl + " (from " + (SourceDetail ?? AdmiralTargetResolver.ServerUrlEnvironmentVariable) + ")";
                case AdmiralTargetSourceEnum.Profile:
                    return "profile '" + ProfileName + "' (" + BaseUrl + ", the active profile)";
                default:
                    return "the local Admiral (" + BaseUrl + ")";
            }
        }

        /// <summary>
        /// The target as the subject of a sentence, for example "the Admiral at profile 'work' (...)" or "the local Admiral (...)".
        /// </summary>
        /// <returns>Description.</returns>
        public string DescribeAdmiral()
        {
            string description = Describe();
            return description.StartsWith("the ", StringComparison.Ordinal) ? description : "the Admiral at " + description;
        }

        /// <summary>
        /// Describe the credential source without revealing the credential.
        /// </summary>
        /// <returns>Description.</returns>
        public string DescribeCredential()
        {
            switch (CredentialSource)
            {
                case AdmiralCredentialSourceEnum.Flag: return "token from --token";
                case AdmiralCredentialSourceEnum.Environment: return "token from " + AdmiralTargetResolver.TokenEnvironmentVariable;
                case AdmiralCredentialSourceEnum.ProfileStore: return ProfileName == null ? "the session of this machine's Admiral" : "credential stored for profile '" + ProfileName + "'";
                default: return "none";
            }
        }

        /// <summary>
        /// Add the credential to a request header collection: a session as <c>X-Token</c>, which a lockout of the address
        /// does not stop, and any other token as <c>Authorization: Bearer</c>.
        /// </summary>
        /// <param name="headers">Headers.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="headers"/> is null.</exception>
        public void ApplyCredentials(HttpRequestHeaders headers)
        {
            if (headers == null) throw new ArgumentNullException(nameof(headers));
            headers.Remove("Authorization");
            headers.Remove("X-Token");
            if (String.IsNullOrEmpty(Token)) return;
            if (CredentialTokens.IsSession(Token)) headers.TryAddWithoutValidation("X-Token", Token);
            else headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        }

        /// <summary>
        /// True when a URL host names this machine's loopback interface (localhost, 127.0.0.0/8, ::1).
        /// </summary>
        /// <param name="host">Host.</param>
        /// <returns>True for loopback.</returns>
        public static bool IsLoopbackHost(string? host)
        {
            if (String.IsNullOrWhiteSpace(host)) return false;
            string trimmed = host.Trim().Trim('[', ']');
            if (String.Equals(trimmed, "localhost", StringComparison.OrdinalIgnoreCase)) return true;
            return IPAddress.TryParse(trimmed, out IPAddress? address) && IPAddress.IsLoopback(address);
        }

        #endregion
    }
}

namespace Armada.Core.Services.Chat.Teams
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Checks that a call to the Admiral comes from Microsoft for one bot: the token is signed with RS256 by a key Microsoft
    /// publishes and endorses for Teams, is meant for this bot, has not run out, and names the same service as the activity.
    /// There is no way to turn it off. Thread safe.
    /// </summary>
    internal sealed class TeamsTokenValidator
    {
        internal const string Issuer = "https://api.botframework.com";

        internal const string Channel = "msteams";

        private static readonly JsonSerializerOptions _AnyCase = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private static readonly TimeSpan _Skew = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan _KeysFor = TimeSpan.FromHours(24);
        private static readonly TimeSpan _UnknownKeyPause = TimeSpan.FromMinutes(5);
        private readonly TimeProvider _Time;
        private readonly string _OpenId;
        private readonly bool _AllowsPlainHttp;
        private readonly SemaphoreSlim _One = new SemaphoreSlim(1, 1);
        private volatile IReadOnlyList<TeamsKey> _Keys = Array.Empty<TeamsKey>();
        private DateTime _ReadUtc = DateTime.MinValue;

        internal TeamsTokenValidator(TeamsAddresses addresses, TimeProvider time)
        {
            _OpenId = addresses.OpenId;
            _AllowsPlainHttp = addresses.AllowsPlainHttp;
            _Time = time;
        }

        /// <summary>
        /// Check a call.
        /// </summary>
        /// <returns>Null when it is from Microsoft, else the status to answer: 401, or 403 for a key that is not endorsed.</returns>
        internal async Task<int?> CheckAsync(ChatHttp http, string? authorization, string appId, string? serviceUrl, CancellationToken token)
        {
            const string scheme = "Bearer ";
            if (authorization == null || !authorization.StartsWith(scheme, StringComparison.OrdinalIgnoreCase)) return 401;
            string[] parts = authorization.Substring(scheme.Length).Trim().Split('.');
            if (parts.Length != 3) return 401;
            byte[]? head = Decode(parts[0]);
            byte[]? claimed = Decode(parts[1]);
            byte[]? signature = Decode(parts[2]);
            if (head == null || claimed == null || signature == null) return 401;
            TeamsJwtHeader? header = ChatHttp.Read<TeamsJwtHeader>(Encoding.UTF8.GetString(head));
            TeamsJwtClaims? claims = ReadClaims(claimed);
            // The algorithm is fixed, whatever the token says it is.
            if (header == null || claims == null || header.Alg != "RS256" || String.IsNullOrEmpty(header.Kid)) return 401;
            // What the token claims is read first, so that a call for nobody costs no request to Microsoft.
            long now = _Time.GetUtcNow().ToUnixTimeSeconds();
            long skew = (long)_Skew.TotalSeconds;
            if (claims.Iss != Issuer || claims.Aud == null || !String.Equals(claims.Aud, appId, StringComparison.OrdinalIgnoreCase)) return 401;
            if (claims.Exp == null || now > claims.Exp.Value + skew || (claims.Nbf != null && now < claims.Nbf.Value - skew)) return 401;
            if (String.IsNullOrEmpty(serviceUrl) || !String.Equals(claims.ServiceUrl?.TrimEnd('/'), serviceUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)) return 401;
            TeamsKey? key = await FindAsync(http, header.Kid, token).ConfigureAwait(false);
            if (key == null || !Verify(key, parts[0] + "." + parts[1], signature)) return 401;
            return key.Endorsements != null && key.Endorsements.Contains(Channel, StringComparer.Ordinal) ? null : 403;
        }

        private async Task<TeamsKey?> FindAsync(ChatHttp http, string kid, CancellationToken token)
        {
            TeamsKey? known = _Keys.FirstOrDefault(k => k.Kid == kid);
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            if (known != null && now - _ReadUtc < _KeysFor) return known;
            await _One.WaitAsync(token).ConfigureAwait(false);
            try
            {
                known = _Keys.FirstOrDefault(k => k.Kid == kid);
                if (known != null && now - _ReadUtc < _KeysFor) return known;
                // A token that names an unknown key reads the list again, and not at will.
                if (known == null && _Keys.Count > 0 && now - _ReadUtc < _UnknownKeyPause) return null;
                TeamsOpenId? open = ChatHttp.Read<TeamsOpenId>(await GetAsync(http, _OpenId, token).ConfigureAwait(false));
                if (open?.JwksUri == null || !(open.JwksUri.StartsWith("https://", StringComparison.Ordinal) || _AllowsPlainHttp)) return null;
                TeamsKeys? keys = ChatHttp.Read<TeamsKeys>(await GetAsync(http, open.JwksUri, token).ConfigureAwait(false));
                if (keys?.Keys == null || keys.Keys.Count == 0) return null;
                _Keys = keys.Keys;
                _ReadUtc = now;
                return _Keys.FirstOrDefault(k => k.Kid == kid);
            }
            finally
            {
                _One.Release();
            }
        }

        private static async Task<string> GetAsync(ChatHttp http, string url, CancellationToken token)
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
            ChatHttpAnswer answer = await http.SendAsync(request, token).ConfigureAwait(false);
            return answer.IsSuccess ? answer.Body : throw new ChatConnectorException("http_" + answer.Status, "Microsoft's list of keys could not be read.", false);
        }

        private static bool Verify(TeamsKey key, string signed, byte[] signature)
        {
            byte[]? modulus = key.N == null ? null : Decode(key.N);
            byte[]? exponent = key.E == null ? null : Decode(key.E);
            // A key shorter than 2048 bits is none that Microsoft uses.
            if (key.Kty != "RSA" || modulus == null || exponent == null || modulus.Length < 256) return false;
            try
            {
                using RSA rsa = RSA.Create(new RSAParameters { Modulus = modulus, Exponent = exponent });
                return rsa.VerifyData(Encoding.ASCII.GetBytes(signed), signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
            catch (CryptographicException)
            {
                return false;
            }
        }

        // Microsoft writes serviceurl in its tokens and serviceUrl in its documentation.
        private static TeamsJwtClaims? ReadClaims(byte[] json)
        {
            try { return JsonSerializer.Deserialize<TeamsJwtClaims>(json, _AnyCase); }
            catch (JsonException) { return null; }
        }

        private static byte[]? Decode(string value)
        {
            string text = value.Replace('-', '+').Replace('_', '/');
            text = text.PadRight(text.Length + (4 - text.Length % 4) % 4, '=');
            try { return Convert.FromBase64String(text); }
            catch (FormatException) { return null; }
        }
    }
}

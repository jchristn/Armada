namespace Armada.Core.Services.Chat.Teams
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The access token of a Teams app, kept in memory until shortly before it runs out. Thread safe.
    /// </summary>
    internal sealed class TeamsTokenSource
    {
        private static readonly TimeSpan _Early = TimeSpan.FromMinutes(5);
        private readonly ChatHttp _Http;
        private readonly ChatConnectorContext _Context;
        private readonly TeamsAddresses _Addresses;
        private readonly SemaphoreSlim _One = new SemaphoreSlim(1, 1);
        private string? _Token = null;
        private DateTime _UntilUtc = DateTime.MinValue;

        internal TeamsTokenSource(ChatHttp http, ChatConnectorContext context, TeamsAddresses addresses)
        {
            _Http = http;
            _Context = context;
            _Addresses = addresses;
        }

        internal async Task<string> GetAsync(bool fresh, CancellationToken token)
        {
            await _One.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (!fresh && _Token != null && DateTime.UtcNow < _UntilUtc) return _Token;
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _Addresses.Login + Uri.EscapeDataString(_Context.Connection.WorkspaceId ?? "") + "/oauth2/v2.0/token");
                request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials", ["client_id"] = _Context.Connection.AppId ?? "", ["client_secret"] = _Context.Secret, ["scope"] = "https://api.botframework.com/.default"
                });
                ChatHttpAnswer answer = await _Http.SendAsync(request, token).ConfigureAwait(false);
                TeamsToken? read = ChatHttp.Read<TeamsToken>(answer.Body);
                if (!answer.IsSuccess || String.IsNullOrEmpty(read?.AccessToken))
                {
                    bool refused = answer.Status >= 400 && answer.Status < 500;
                    throw new ChatConnectorException(read?.Error ?? "bad_answer", refused
                        ? "Microsoft does not accept the app's credentials. Check the tenant id, the app id and the client secret, which also runs out." : "Microsoft's sign-in did not answer as expected. Armada tries again.", refused);
                }

                _Token = read.AccessToken;
                _UntilUtc = DateTime.UtcNow.AddSeconds(read.ExpiresIn ?? 600) - _Early;
                return _Token;
            }
            finally
            {
                _One.Release();
            }
        }
    }
}

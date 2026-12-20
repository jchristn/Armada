namespace Test.Shared.Suites.A2A
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat.Teams;
    using Armada.Proxy.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// E2E.TeamsProxy (AG-16.18): Microsoft's calls reach an Admiral at home through a real proxy, which checks them first. The
    /// stand-in for Microsoft is on loopback.
    /// </summary>
    public sealed class TeamsProxySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.TeamsProxy";
        private const string _Text = "the quarterly figures are late";
        private const string _Other = "33333333-3333-3333-3333-333333333333";

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Teams through the proxy to an Admiral behind a router", new List<TestCaseDescriptor>
            {
                Case("relayed", "A call that Microsoft signed reaches the Admiral, and neither the proxy nor the request history keeps its text", TestTags.Positive, RelayedAsync),
                Case("refused", "A wrong, old or foreign call is refused by the proxy and never reaches the Admiral", TestTags.Negative, RefusedAsync),
                Case("changed", "A connection that gets another bot or is turned off is followed, and nothing else of the chat API has an address", TestTags.Positive, ChangedAsync)
            });
        }

        private static async Task RelayedAsync(ProxiedAdmiral home, FakeTeams microsoft, ChatConnection connection)
        {
            using HttpClient caller = new HttpClient();
            await AssertAnswerAsync(200, caller, home, connection, microsoft.Sign(Claims(microsoft)), Activity(microsoft), "signed").ConfigureAwait(false);
            AssertEqual(1L, home.Proxy.Teams.CountOf(_Instance));
            AssertEqual(0L, home.Proxy.Teams.RefusedOf(_Instance));
            List<RequestHistoryEntry> seen = await SeenAsync(home, 1).ConfigureAwait(false);
            RequestHistoryRecord kept = (await home.World.Db.RequestHistory.ReadAsync(seen.Single().Id).ConfigureAwait(false))!;
            AssertEqual(RequestHistoryCaptureService.PrivateRequestPlaceholder, kept.Detail!.RequestBodyText);
            AssertFalse((kept.Detail.RequestHeadersJson ?? "").Contains("eyJ", StringComparison.Ordinal), "nor the token");
            foreach (string file in Directory.GetFiles(home.Settings.DataDirectory, "*", SearchOption.AllDirectories))
            {
                using FileStream open = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using StreamReader reader = new StreamReader(open);
                string text = await reader.ReadToEndAsync().ConfigureAwait(false);
                AssertFalse(text.Contains(_Text, StringComparison.Ordinal) || text.Contains(FakeTeams.Secret, StringComparison.Ordinal), file);
            }
        }

        private static async Task RefusedAsync(ProxiedAdmiral home, FakeTeams microsoft, ChatConnection connection)
        {
            using HttpClient caller = new HttpClient();
            using RSA forger = RSA.Create(2048);
            string good = Claims(microsoft);
            string body = Activity(microsoft);
            string signed = microsoft.Sign(good);
            long refused = 0;
            async Task RefuseAsync(int status, string? authorization, string content, string why, ChatConnection? other = null)
            {
                await AssertAnswerAsync(status, caller, home, other ?? connection, authorization, content, why).ConfigureAwait(false);
                AssertEqual(++refused, home.Proxy.Teams.RefusedOf(_Instance), why + " is counted");
                AssertEqual(0L, home.Proxy.Teams.CountOf(_Instance), why + " stays at the proxy");
            }

            await RefuseAsync(401, null, body, "no token").ConfigureAwait(false);
            await RefuseAsync(401, "Bearer nonsense", body, "no real token").ConfigureAwait(false);
            await RefuseAsync(401, microsoft.Sign(good, null, forger), body, "a forged signature").ConfigureAwait(false);
            await RefuseAsync(401, microsoft.Sign(good, "{\"alg\":\"none\",\"kid\":\"k1\"}"), body, "no algorithm").ConfigureAwait(false);
            await RefuseAsync(401, microsoft.Sign(Claims(microsoft, -7200)), body, "an old call").ConfigureAwait(false);
            await RefuseAsync(401, microsoft.Sign(Claims(microsoft, 3600)), body, "a call from the future").ConfigureAwait(false);
            await RefuseAsync(401, microsoft.Sign(good.Replace("api.botframework.com", "example.com", StringComparison.Ordinal)), body, "another issuer").ConfigureAwait(false);
            await RefuseAsync(401, microsoft.Sign(good.Replace(FakeTeams.App, _Other, StringComparison.Ordinal)), body, "a token for another bot").ConfigureAwait(false);
            await RefuseAsync(401, signed, body.Replace("/emea/", "/elsewhere/", StringComparison.Ordinal), "another service address").ConfigureAwait(false);
            await RefuseAsync(403, signed, body.Replace(FakeTeams.Tenant, _Other, StringComparison.Ordinal), "another tenant").ConfigureAwait(false);
            await RefuseAsync(403, signed, body.Replace("28:" + FakeTeams.App, "28:" + _Other, StringComparison.Ordinal), "another recipient").ConfigureAwait(false);
            await RefuseAsync(403, signed, body.Replace("msteams", "webchat", StringComparison.Ordinal), "another channel").ConfigureAwait(false);
            await RefuseAsync(413, signed, new string('x', TeamsCallCheck.MaxBodyBytes + 1), "too large").ConfigureAwait(false);
            ChunkedFlood flood = await ChunkedFlood.PostAsync(home.Address + "/api/v1/chat/connections/" + connection.Id + "/teams", 64L * 1024 * 1024, signed).ConfigureAwait(false);
            AssertTrue(flood.Supplied < 16L * 1024 * 1024, "the proxy took " + flood.Supplied + " bytes of a 64 MiB body with no length (O-28)");
            AssertTrue(flood.Status == 0 || flood.Status == 413, "too large without a length: " + flood.Status);
            AssertEqual(++refused, home.Proxy.Teams.RefusedOf(_Instance), "too large without a length is counted");
            await RefuseAsync(404, signed, body, "an unknown connection", new ChatConnection { Id = "chc_nobody" }).ConfigureAwait(false);
            using (HttpResponseMessage read = await caller.GetAsync(home.Address + connection.InboundPath).ConfigureAwait(false)) AssertEqual(HttpStatusCode.MethodNotAllowed, read.StatusCode);

            microsoft.Endorsement = "webchat";
            home.Proxy.Teams.Check = Check(microsoft);
            refused++;
            await RefuseAsync(403, signed, body, "a key for another service").ConfigureAwait(false);
            TeamsAddresses gone = Addresses(microsoft);
            gone.OpenId = microsoft.Root + "nothing";
            home.Proxy.Teams.Check = new TeamsCallCheck(new OutboundAddressPolicy("127.0.0.0/8"), TimeProvider.System, gone);
            await RefuseAsync(503, signed, body, "keys that cannot be read").ConfigureAwait(false);
            // Outside a test, the proxy reads keys from public addresses only.
            home.Proxy.Teams.Check = new TeamsCallCheck(new OutboundAddressPolicy(), TimeProvider.System, Addresses(microsoft));
            await RefuseAsync(503, signed, body, "keys at a private address").ConfigureAwait(false);

            await AssertAnswerAsync(404, caller, home, connection, signed, body, "another instance", "/instances/nobody").ConfigureAwait(false);
            home.Settings.TeamsRelay = false;
            await AssertAnswerAsync(404, caller, home, connection, signed, body, "the relay is off").ConfigureAwait(false);
            home.Settings.TeamsCallsPerMinute = 1;
            await AssertAnswerAsync(429, caller, home, connection, signed, body, "too many calls").ConfigureAwait(false);
            await Task.Delay(500).ConfigureAwait(false);
            AssertEqual(0, (await SeenAsync(home, 0).ConfigureAwait(false)).Count, "the Admiral saw none of them");
        }

        private static async Task ChangedAsync(ProxiedAdmiral home, FakeTeams microsoft, ChatConnection connection)
        {
            using HttpClient caller = new HttpClient();
            string signed = microsoft.Sign(Claims(microsoft));
            string body = Activity(microsoft);
            await home.World.Person.Chat.UpdateConnectionAsync(connection.Id, new ChatConnectionRequest { AppId = _Other }).ConfigureAwait(false);
            await AssertAnswerAsync(401, caller, home, connection, signed, body, "the connection is another bot").ConfigureAwait(false);
            await home.World.Person.Chat.UpdateConnectionAsync(connection.Id, new ChatConnectionRequest { AppId = FakeTeams.App }).ConfigureAwait(false);
            await AssertAnswerAsync(200, caller, home, connection, signed, body, "and this one again").ConfigureAwait(false);
            await home.World.Person.Chat.UpdateConnectionAsync(connection.Id, new ChatConnectionRequest { Enabled = false }).ConfigureAwait(false);
            await AssertAnswerAsync(404, caller, home, connection, signed, body, "turned off, which the Admiral says itself").ConfigureAwait(false);
            foreach (string path in new[] { "/api/v1/chat/connections/" + connection.Id, "/api/v1/chat/connections/" + connection.Id + "/link-code", "/api/v1/chat/connections/" + connection.Id + "/teams/x" })
            {
                using HttpResponseMessage other = await caller.PostAsync(home.Address + path, new StringContent("{}")).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.NotFound, other.StatusCode, path);
            }
        }

        private const string _Instance = "home-admiral";

        private static string Claims(FakeTeams microsoft, long shift = 0)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + shift;
            return "{\"serviceurl\":\"" + microsoft.Root + "emea/\",\"nbf\":" + now + ",\"exp\":" + (now + 3600) + ",\"iss\":\"https://api.botframework.com\",\"aud\":\"" + FakeTeams.App + "\"}";
        }

        private static string Activity(FakeTeams microsoft)
        {
            return "{\"type\":\"message\",\"id\":\"1\",\"timestamp\":\"2026-12-19T10:00:00Z\",\"serviceUrl\":\"" + microsoft.Root + "emea/\",\"channelId\":\"msteams\",\"from\":{\"id\":\"29:ada\",\"name\":\"Ada\"},"
                + "\"conversation\":{\"isGroup\":true,\"conversationType\":\"channel\",\"tenantId\":\"" + FakeTeams.Tenant + "\",\"id\":\"19:a@thread.tacv2;messageid=1\"},\"recipient\":{\"id\":\"28:" + FakeTeams.App + "\",\"name\":\"Armada\"},"
                + "\"textFormat\":\"plain\",\"text\":\"" + _Text + "\",\"channelData\":{\"tenant\":{\"id\":\"" + FakeTeams.Tenant + "\"},\"channel\":{\"id\":\"19:a@thread.tacv2\"}}}";
        }

        private static TeamsAddresses Addresses(FakeTeams microsoft)
        {
            return new TeamsAddresses { Login = microsoft.Root + "login/", OpenId = microsoft.Root + "openid", Service = microsoft.Root + "service/", AllowsPlainHttp = true };
        }

        private static TeamsCallCheck Check(FakeTeams microsoft)
        {
            return new TeamsCallCheck(new OutboundAddressPolicy("127.0.0.0/8"), TimeProvider.System, Addresses(microsoft));
        }

        private static async Task AssertAnswerAsync(int status, HttpClient caller, ProxiedAdmiral home, ChatConnection connection, string? authorization, string body, string why, string? instance = null)
        {
            string address = instance == null ? home.Address : home.Address.Substring(0, home.Address.IndexOf("/instances/", StringComparison.Ordinal)) + instance;
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, address + "/api/v1/chat/connections/" + connection.Id + "/teams") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            if (authorization != null) request.Headers.TryAddWithoutValidation("Authorization", authorization);
            using HttpResponseMessage answer = await caller.SendAsync(request).ConfigureAwait(false);
            string text = await answer.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(status, (int)answer.StatusCode, why + ": " + text);
        }

        // The calls that reached the Admiral, as its request history has them.
        private static async Task<List<RequestHistoryEntry>> SeenAsync(ProxiedAdmiral home, int count)
        {
            List<RequestHistoryEntry> seen = new List<RequestHistoryEntry>();
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                seen = (await home.World.Db.RequestHistory.EnumerateAsync(new RequestHistoryQuery { Method = "POST", MaxResults = 200 }).ConfigureAwait(false)).Objects.Where(e => (e.Route ?? "").EndsWith("/teams", StringComparison.Ordinal)).ToList();
                return seen.Count >= count;
            }, 10000).ConfigureAwait(false);
            return seen;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<ProxiedAdmiral, FakeTeams, ChatConnection, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async (CancellationToken token) =>
            {
                using FakeTeams microsoft = new FakeTeams();
                using ProxiedAdmiral home = await ProxiedAdmiral.StartAsync("teams-proxy", _Instance, "teams-proxy-password").ConfigureAwait(false);
                UseLocal(home, microsoft);
                home.Proxy.Teams.Check = Check(microsoft);
                home.Proxy.Teams.Bots = new TeamsBotCache(home.Proxy.Registry, TimeSpan.Zero);
                await RemoteVault.AllowAsync(home.World.Db, home.World.Server.Server!.Components.OutboundPolicy, Constants.DefaultTenantId, "127.0.0.0/8").ConfigureAwait(false);
                ChatConnection connection = (await home.World.Person.Chat.CreateConnectionAsync(new ChatConnectionRequest { Name = "teams", Provider = ChatProviderEnum.Teams, WorkspaceId = FakeTeams.Tenant, AppId = FakeTeams.App, ClientSecret = FakeTeams.Secret }).ConfigureAwait(false))!;
                await body(home, microsoft, connection).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }

        private static void UseLocal(ProxiedAdmiral home, FakeTeams microsoft)
        {
            TeamsAddresses used = home.World.Server.Server!.Components.Chat.Teams.Addresses;
            TeamsAddresses local = Addresses(microsoft);
            used.Login = local.Login;
            used.OpenId = local.OpenId;
            used.Service = local.Service;
            used.AllowsPlainHttp = true;
        }
    }
}

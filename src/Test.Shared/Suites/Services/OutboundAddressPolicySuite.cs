namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The outbound address policy (AG-4.3): public addresses only by default, a tenant's allowed private networks, hosted
    /// mode ignoring them, the check at connect time, and redirects checked hop by hop.
    /// </summary>
    public sealed class OutboundAddressPolicySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.OutboundAddressPolicy";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Outbound address policy", new List<TestCaseDescriptor>
            {
                Case("internal_addresses_are_refused_by_default", "Loopback, private, link-local and metadata addresses are refused; public ones pass", TestTags.Negative, DefaultAsync),
                Case("host_names_are_checked_by_their_addresses", "A name that resolves only to internal addresses is refused", TestTags.Negative, NamesAsync),
                Case("a_tenant_allows_its_own_private_networks", "An allowed network opens for its tenant only, and a change takes effect at once", TestTags.Positive, TenantAsync),
                Case("hosted_mode_ignores_the_allow_list", "A hosted Admiral refuses internal addresses whatever a tenant allowed", TestTags.Negative, HostedAsync),
                Case("networks_are_addresses_or_ranges", "An allowed network is an address or CIDR range, never a host name", TestTags.Negative, NetworksAsync),
                Case("the_connection_is_checked_too", "A name that passed the check but connects to an internal address is refused", TestTags.Negative, ConnectAsync),
                Case("redirects_are_checked_hop_by_hop", "A redirect to a refused address is refused; credentials stay with their origin", TestTags.Negative, RedirectAsync)
            });
        }

        private static async Task DefaultAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            OutboundAddressPolicy policy = new OutboundAddressPolicy(db.Driver, new ArmadaSettings());
            foreach (string url in new[] { "http://127.0.0.1/", "http://10.0.0.1/", "http://192.168.1.5:8080/x", "http://172.16.0.1/", "http://169.254.169.254/latest/meta-data", "http://[::1]/", "http://[fe80::1]/", "http://0.0.0.0/" })
                AssertNotNull(await policy.CheckAsync("ten_out", url, ct).ConfigureAwait(false), url);
            AssertNull(await policy.CheckAsync("ten_out", "https://93.184.216.34/agent-card.json", ct).ConfigureAwait(false), "public address");
            AssertNotNull(await policy.CheckAsync("ten_out", "not a url", ct).ConfigureAwait(false), "not absolute");
            await AssertThrowsAsync<OutboundUrlRefusedException>(() => policy.EnsureAllowedAsync("ten_out", "http://127.0.0.1:1/", "url", ct)).ConfigureAwait(false);
            string? refusal = await policy.CheckAsync("ten_out", "http://10.0.0.1/", ct).ConfigureAwait(false);
            AssertContains("allowed-networks", refusal!, "the refusal says how to allow it");
        }

        private static async Task NamesAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            OutboundAddressPolicy policy = new OutboundAddressPolicy(db.Driver, new ArmadaSettings(), FakeResolver);
            AssertNotNull(await policy.CheckAsync("ten_out", "https://internal.example/", ct).ConfigureAwait(false), "internal name");
            AssertNull(await policy.CheckAsync("ten_out", "https://public.example/", ct).ConfigureAwait(false), "public name");
            AssertNotNull(await policy.CheckAsync("ten_out", "https://nowhere.example/", ct).ConfigureAwait(false), "unresolvable name");
        }

        private static async Task TenantAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            OutboundAddressPolicy policy = new OutboundAddressPolicy(db.Driver, new ArmadaSettings(), FakeResolver);
            AssertNotNull(await policy.CheckAsync("ten_out", "http://10.1.2.3/", ct).ConfigureAwait(false), "before the list");
            await AllowAsync(db, policy, "ten_out", "10.1.0.0/16", ct).ConfigureAwait(false);
            AssertNull(await policy.CheckAsync("ten_out", "http://10.1.2.3/", ct).ConfigureAwait(false), "inside the range");
            AssertNull(await policy.CheckAsync("ten_out", "https://internal.example/", ct).ConfigureAwait(false), "a name inside the range");
            AssertNotNull(await policy.CheckAsync("ten_out", "http://10.2.0.1/", ct).ConfigureAwait(false), "outside the range");
            AssertNotNull(await policy.CheckAsync("ten_other", "http://10.1.2.3/", ct).ConfigureAwait(false), "another tenant");
            AssertNotNull(await policy.CheckAsync(null, "http://10.1.2.3/", ct).ConfigureAwait(false), "no tenant");
            await db.Driver.OutboundAllowedNetworks.ReplaceAsync("ten_out", new List<OutboundAllowedNetwork>(), ct).ConfigureAwait(false);
            policy.Invalidate("ten_out");
            AssertNotNull(await policy.CheckAsync("ten_out", "http://10.1.2.3/", ct).ConfigureAwait(false), "after the list is emptied");
        }

        private static async Task HostedAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            OutboundAddressPolicy policy = new OutboundAddressPolicy(db.Driver, new ArmadaSettings { HostedMode = true });
            await AllowAsync(db, policy, "ten_out", "10.1.0.0/16", ct).ConfigureAwait(false);
            string? refusal = await policy.CheckAsync("ten_out", "http://10.1.2.3/", ct).ConfigureAwait(false);
            AssertNotNull(refusal, "the tenant's list does not count");
            AssertContains("hosted", refusal);
            AssertNull(await policy.CheckAsync("ten_out", "https://93.184.216.34/", ct).ConfigureAwait(false));
        }

        private static Task NetworksAsync(CancellationToken ct)
        {
            foreach (string good in new[] { "10.0.0.0/8", "192.168.1.10", "fd00::/8", "::1" })
                AssertTrue(OutboundAddressPolicy.IsNetwork(good), good);
            foreach (string bad in new[] { "", "internal.example", "10.0.0.0/33", "10.0.0", "*.corp" })
                AssertFalse(OutboundAddressPolicy.IsNetwork(bad), bad);
            return Task.CompletedTask;
        }

        private static async Task ConnectAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            using Responder target = new Responder(_ => new Reply(200, null));
            // The check sees a public address; the connection resolves the name again and reaches loopback.
            OutboundAddressPolicy policy = new OutboundAddressPolicy(db.Driver, new ArmadaSettings(), (host, token) => Task.FromResult(new[] { IPAddress.Parse("93.184.216.34") }));
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:" + target.Port + "/");
            await AssertThrowsAsync<OutboundUrlRefusedException>(() => policy.SendAsync("ten_out", request, ct), "rebinding to loopback").ConfigureAwait(false);
            AssertEqual(0, target.Requests.Count, "nothing reached the listener");
        }

        private static async Task RedirectAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            using Responder other = new Responder(_ => new Reply(200, null));
            using Responder target = new Responder(path => path switch
            {
                "/to-metadata" => new Reply(302, "http://169.254.169.254/latest/meta-data"),
                "/same" => new Reply(302, "/done"),
                "/cross" => new Reply(302, "http://127.0.0.1:" + other.Port + "/done"),
                _ => new Reply(200, null)
            });
            OutboundAddressPolicy policy = new OutboundAddressPolicy(db.Driver, new ArmadaSettings());
            await AllowAsync(db, policy, "ten_out", "127.0.0.1", ct).ConfigureAwait(false);
            string root = "http://127.0.0.1:" + target.Port;

            using HttpRequestMessage toMetadata = new HttpRequestMessage(HttpMethod.Get, root + "/to-metadata");
            OutboundUrlRefusedException? refused = null;
            try
            {
                using HttpResponseMessage response = await policy.SendAsync("ten_out", toMetadata, ct).ConfigureAwait(false);
            }
            catch (OutboundUrlRefusedException ex)
            {
                refused = ex;
            }

            AssertNotNull(refused, "the redirect to the metadata address is refused");
            AssertContains("redirect", refused.Message);

            using HttpRequestMessage same = new HttpRequestMessage(HttpMethod.Get, root + "/same");
            same.Headers.TryAddWithoutValidation("Authorization", "Bearer kept");
            using (HttpResponseMessage response = await policy.SendAsync("ten_out", same, ct).ConfigureAwait(false))
                AssertEqual(HttpStatusCode.OK, response.StatusCode);
            AssertEqual("Bearer kept", target.Authorization("/done"), "same origin keeps the credential");

            using HttpRequestMessage cross = new HttpRequestMessage(HttpMethod.Get, root + "/cross");
            cross.Headers.TryAddWithoutValidation("Authorization", "Bearer dropped");
            using (HttpResponseMessage response = await policy.SendAsync("ten_out", cross, ct).ConfigureAwait(false))
                AssertEqual(HttpStatusCode.OK, response.StatusCode);
            AssertTrue(other.Requests.ContainsKey("/done"), "the other origin was reached");
            AssertNull(other.Authorization("/done"), "another origin gets no credential");
        }

        private static async Task AllowAsync(TestDatabase db, OutboundAddressPolicy policy, string tenantId, string network, CancellationToken ct)
        {
            await db.Driver.OutboundAllowedNetworks.ReplaceAsync(tenantId, new List<OutboundAllowedNetwork>
            {
                new OutboundAllowedNetwork { TenantId = tenantId, Network = network, AddedByUserId = "usr_out" }
            }, ct).ConfigureAwait(false);
            policy.Invalidate(tenantId);
        }

        private static Task<IPAddress[]> FakeResolver(string host, CancellationToken token)
        {
            return host switch
            {
                "internal.example" => Task.FromResult(new[] { IPAddress.Parse("10.1.9.9") }),
                "public.example" => Task.FromResult(new[] { IPAddress.Parse("93.184.216.34") }),
                _ => Task.FromResult(Array.Empty<IPAddress>())
            };
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }

        private sealed class Reply
        {
            public int Status { get; }

            public string? Location { get; }

            public Reply(int status, string? location)
            {
                Status = status;
                Location = location;
            }
        }

        private sealed class Responder : IDisposable
        {
            private readonly HttpListener _Listener;
            private readonly Func<string, Reply> _Answer;

            public int Port { get; }

            public ConcurrentDictionary<string, string> Requests { get; } = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

            public Responder(Func<string, Reply> answer)
            {
                _Answer = answer;
                _Listener = TestPorts.StartHttpListener(port => new[] { "http://127.0.0.1:" + port + "/" }, out int bound);
                Port = bound;
                _ = LoopAsync();
            }

            public string? Authorization(string path)
            {
                return Requests.TryGetValue(path, out string? value) && value.Length > 0 ? value : null;
            }

            public void Dispose()
            {
                try
                {
                    _Listener.Stop();
                    _Listener.Close();
                }
                catch (ObjectDisposedException)
                {
                }
            }

            private async Task LoopAsync()
            {
                while (true)
                {
                    HttpListenerContext context;
                    try
                    {
                        context = await _Listener.GetContextAsync().ConfigureAwait(false);
                    }
                    catch (Exception)
                    {
                        return;
                    }

                    string path = context.Request.Url?.AbsolutePath ?? "/";
                    Requests[path] = context.Request.Headers["Authorization"] ?? "";
                    Reply reply = _Answer(path);
                    context.Response.StatusCode = reply.Status;
                    if (reply.Location != null) context.Response.Headers["Location"] = reply.Location;
                    context.Response.ContentLength64 = 0;
                    context.Response.Close();
                }
            }
        }
    }
}

namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What the .NET client does with an act that needs fresh proof, and the person's session in the Harbor app, which
    /// uses it.
    /// </summary>
    public sealed class ClientElevationSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.Elevation";
        private const string Url = "http://localhost:1";
        private const string Refusal = "{\"Error\":\"Forbidden\",\"Message\":\"Confirm\",\"Data\":{\"Code\":\"ElevationRequired\"}}";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("refused_together_asks_once", "Requests refused together ask for the password once, also when the person gives up", async () =>
            {
                foreach (bool givesUp in new bool[] { false, true })
                {
                    int asked = 0;
                    bool elevated = false;
                    TaskCompletionSource<string?> answer = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
                    StubHttpHandler stub = new StubHttpHandler();
                    stub.On("POST", "/api/v1/account/elevate", body => { elevated = true; return StubHttpHandler.Response(HttpStatusCode.OK, "{\"Elevation\":\"elv_1\"}"); });
                    stub.On("POST", "/api/v1/credentials", body => elevated ? StubHttpHandler.Response(HttpStatusCode.Created, "{}") : StubHttpHandler.Response(HttpStatusCode.Forbidden, Refusal));
                    ArmadaClientOptions options = new ArmadaClientOptions(Url)
                    {
                        Token = "ses",
                        AskPassword = token => { Interlocked.Increment(ref asked); return answer.Task; }
                    };
                    using (ArmadaClient client = new ArmadaClient(options, stub))
                    {
                        Task<bool>[] calls = Enumerable.Range(0, 3).Select(i => SucceedsAsync(client)).ToArray();
                        DateTime limit = DateTime.UtcNow.AddSeconds(10);
                        while ((stub.RequestsFor("POST", "/api/v1/credentials").Count() < 3 || asked == 0) && DateTime.UtcNow < limit) await Task.Delay(10).ConfigureAwait(false);
                        await Task.Delay(100).ConfigureAwait(false);
                        answer.SetResult(givesUp ? null : "password");
                        bool[] done = await Task.WhenAll(calls).ConfigureAwait(false);
                        AssertTrue(done.All(ok => ok != givesUp), "the requests share the answer");
                        AssertEqual(1, asked, "asked once");
                        AssertEqual(givesUp ? 3 : 6, stub.RequestsFor("POST", "/api/v1/credentials").Count(), "each request is sent again at most once");
                    }
                }
            }));

            cases.Add(Case("needs_you_answer_asks", "A Needs You answer or an approval that runs a command on a host asks for the password and is sent again (the TUI's path)", async () =>
            {
                int asked = 0;
                bool elevated = false;
                StubHttpHandler stub = new StubHttpHandler();
                stub.On("POST", "/api/v1/account/elevate", body => { elevated = true; return StubHttpHandler.Response(HttpStatusCode.OK, "{\"Elevation\":\"elv_1\"}"); });
                stub.On("POST", "/api/v1/inbox/aap_1/answer", body => elevated ? StubHttpHandler.Response(HttpStatusCode.OK, "{\"Option\":\"approve\"}") : StubHttpHandler.Response(HttpStatusCode.Forbidden, Refusal));
                ArmadaClientOptions options = new ArmadaClientOptions(Url)
                {
                    Token = "ses",
                    AskPassword = token => { Interlocked.Increment(ref asked); return Task.FromResult<string?>("password"); }
                };
                using (ArmadaClient client = new ArmadaClient(options, stub))
                {
                    InboxAnswer? answered = await client.Inbox.AnswerAsync("aap_1", new InboxAnswerRequest { Option = "approve" }).ConfigureAwait(false);
                    AssertEqual("approve", answered?.Option, "the answer is taken after the password");
                    AssertEqual(1, asked, "asked once");
                    AssertEqual(2, stub.RequestsFor("POST", "/api/v1/inbox/aap_1/answer").Count(), "sent again once");
                }
            }));

            cases.Add(Case("typed_refusal", "Without a password callback ElevationRequired is raised as its own exception type, and other refusals are not", async () =>
            {
                StubHttpHandler stub = new StubHttpHandler();
                stub.On("POST", "/api/v1/credentials", body => StubHttpHandler.Response(HttpStatusCode.Forbidden, Refusal));
                stub.On("DELETE", "/api/v1/credentials/crd_1", body => StubHttpHandler.Response(HttpStatusCode.Forbidden, "{\"Error\":\"Forbidden\",\"Message\":\"No\",\"Data\":{\"Code\":\"PersonOnly\"}}"));
                using (ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(Url) { Token = "ses" }, stub))
                {
                    ArmadaElevationRequiredException? typed = null;
                    try
                    {
                        await client.Credentials.CreateAsync(new Credential { Name = "x" }).ConfigureAwait(false);
                    }
                    catch (ArmadaElevationRequiredException ex)
                    {
                        typed = ex;
                    }

                    AssertNotNull(typed, "raised as ArmadaElevationRequiredException");
                    AssertEqual(403, typed!.StatusCode);
                    AssertEqual("ElevationRequired", typed.Code);
                    AssertEqual("Confirm", typed.Message);
                    Exception? other = null;
                    try
                    {
                        await client.Credentials.DeleteAsync("crd_1").ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        other = ex;
                    }

                    AssertTrue(other is ArmadaApiException && !(other is ArmadaElevationRequiredException), "PersonOnly stays an ArmadaApiException");
                }
            }));

            cases.Add(Case("harbor_person_session", "The Harbor app signs a person in, shares the elevation between its clients, and forgets both", async () =>
            {
                int asked = 0;
                string? signIn = null;
                string baseUrl = Url;
                bool elevated = false;
                StubHttpHandler stub = new StubHttpHandler();
                stub.On("POST", "/api/v1/authenticate", body => { signIn = body; return StubHttpHandler.Response(HttpStatusCode.OK, "{\"Success\":true,\"Token\":\"ses\"}"); });
                stub.Json("GET", "/api/v1/whoami", "{\"User\":{\"Id\":\"usr_1\",\"Email\":\"a@x\"}}");
                stub.Json("DELETE", "/api/v1/account/session", "{}");
                stub.On("POST", "/api/v1/account/elevate", body => { elevated = true; return StubHttpHandler.Response(HttpStatusCode.OK, "{\"Elevation\":\"elv_1\"}"); });
                stub.On("POST", "/api/v1/credentials", body => elevated ? StubHttpHandler.Response(HttpStatusCode.Created, "{}") : StubHttpHandler.Response(HttpStatusCode.Forbidden, Refusal));
                HarborPersonSession person = new HarborPersonSession(() => baseUrl, token => { asked++; return Task.FromResult<string?>("password"); }, null, stub);
                AssertNull(person.CreateClient(), "nobody is signed in");
                AssertNull(await person.SignInAsync(new AuthenticateRequest { TenantId = "ten_1", Email = "a@x", Password = "password" }).ConfigureAwait(false), "signed in");
                AssertEqual("a@x", person.Email, "who");
                AssertTrue(signIn!.Contains("\"Harbor\"", StringComparison.Ordinal), "names its client");
                for (int i = 0; i < 2; i++)
                {
                    using (ArmadaClient client = person.CreateClient()!) AssertTrue(await SucceedsAsync(client).ConfigureAwait(false), "act " + i);
                }

                AssertEqual(1, asked, "one question for both clients");
                baseUrl = "http://localhost:2";
                AssertNull(person.CreateClient(), "another Admiral");
                AssertFalse(person.IsSignedIn, "forgotten");
            }));

            cases.Add(Case("harbor_person_refused", "A refused sign-in says so and keeps nothing", async () =>
            {
                StubHttpHandler stub = new StubHttpHandler();
                stub.Json("POST", "/api/v1/authenticate", "{\"Success\":false}", HttpStatusCode.Unauthorized);
                HarborPersonSession person = new HarborPersonSession(() => Url, token => Task.FromResult<string?>(null), null, stub);
                string? problem = (await person.SignInAsync(new AuthenticateRequest { Code = "wrong" }).ConfigureAwait(false))?.Text;
                AssertTrue(problem != null && problem.StartsWith("Sign-in failed", StringComparison.Ordinal), problem ?? "no message");
                AssertFalse(person.IsSignedIn, "not signed in");
            }));

            cases.Add(Case("harbor_pairs_as_the_person", "Pairing creates this Harbor's own credential as the signed-in person, behind one password question, and says why it failed", async () =>
            {
                int asked = 0;
                string? sent = null;
                bool elevated = false;
                HttpStatusCode answer = HttpStatusCode.Created;
                StubHttpHandler stub = new StubHttpHandler();
                stub.Json("POST", "/api/v1/authenticate", "{\"Success\":true,\"Token\":\"ses\"}");
                stub.Json("GET", "/api/v1/whoami", "{\"User\":{\"Id\":\"usr_1\",\"Email\":\"a@x\"}}");
                stub.On("POST", "/api/v1/account/elevate", body => { elevated = true; return StubHttpHandler.Response(HttpStatusCode.OK, "{\"Elevation\":\"elv_1\"}"); });
                stub.On("POST", "/api/v1/credentials/harbor", body =>
                {
                    if (!elevated) return StubHttpHandler.Response(HttpStatusCode.Forbidden, Refusal);
                    sent = body;
                    return StubHttpHandler.Response(answer, answer == HttpStatusCode.Created ? "{\"Id\":\"crd_1\",\"BearerToken\":\"its-own\"}" : "{\"Message\":\"That Harbor belongs to somebody else.\"}");
                });
                HarborPersonSession person = new HarborPersonSession(() => Url, token => { asked++; return Task.FromResult<string?>("password"); }, null, stub);
                await AssertThrowsAsync<ArgumentNullException>(() => person.PairAsync(" ", null)).ConfigureAwait(false);
                HarborPairing early = await person.PairAsync("hbr_1", "Desk").ConfigureAwait(false);
                AssertTrue(early.AccessKey == null && early.Problem!.Contains("Sign in", StringComparison.Ordinal), "nobody is signed in");

                AssertNull(await person.SignInAsync(new AuthenticateRequest { TenantId = "ten_1", Email = "a@x", Password = "password" }).ConfigureAwait(false), "signed in");
                HarborPairing paired = await person.PairAsync(" hbr_1 ", "Desk").ConfigureAwait(false);
                AssertEqual("its-own", paired.AccessKey);
                AssertEqual("crd_1", paired.CredentialId, "names the new credential, so the earlier ones can be revoked");
                AssertNull(paired.Problem);
                AssertEqual(1, asked, "asked for the password once");
                AssertTrue(sent!.Contains("\"hbr_1\"", StringComparison.Ordinal) && sent.Contains("\"Desk\"", StringComparison.Ordinal), "names this Harbor");

                answer = HttpStatusCode.Conflict;
                HarborPairing refused = await person.PairAsync("hbr_1", null).ConfigureAwait(false);
                AssertNull(refused.AccessKey);
                AssertContains("somebody else", refused.Problem ?? "");
            }));

            cases.Add(Case("harbor_unpairs_as_the_person", "Unpairing revokes every credential of this Harbor and no other, and says why it failed", async () =>
            {
                List<string> revoked = new List<string>();
                StubHttpHandler stub = new StubHttpHandler();
                stub.Json("POST", "/api/v1/authenticate", "{\"Success\":true,\"Token\":\"ses\"}");
                stub.Json("GET", "/api/v1/whoami", "{\"User\":{\"Id\":\"usr_1\",\"Email\":\"a@x\"}}");
                stub.Json("GET", "/api/v1/credentials", "{\"Objects\":[{\"Id\":\"crd_old\",\"Kind\":\"Harbor\",\"Scope\":\"hbr_1\"},{\"Id\":\"crd_new\",\"Kind\":\"Harbor\",\"Scope\":\"hbr_1\"},{\"Id\":\"crd_other\",\"Kind\":\"Harbor\",\"Scope\":\"hbr_2\"},{\"Id\":\"crd_mine\",\"Kind\":\"Personal\"}]}");
                stub.On("DELETE", "/api/v1/credentials/crd_old", body => StubHttpHandler.Response(HttpStatusCode.NotFound, "{\"Message\":\"Gone.\"}"));
                stub.On("DELETE", "/api/v1/credentials/crd_new", body => { revoked.Add("crd_new"); return StubHttpHandler.Response(HttpStatusCode.OK, "{\"Success\":true}"); });
                HarborPersonSession person = new HarborPersonSession(() => Url, token => Task.FromResult<string?>(null), null, stub);
                await AssertThrowsAsync<ArgumentNullException>(() => person.UnpairAsync(" ")).ConfigureAwait(false);
                AssertContains("Sign in", (await person.UnpairAsync("hbr_1").ConfigureAwait(false))?.Text ?? "", "nobody is signed in");

                AssertNull(await person.SignInAsync(new AuthenticateRequest { TenantId = "ten_1", Email = "a@x", Password = "password" }).ConfigureAwait(false), "signed in");
                AssertNull(await person.UnpairAsync(" hbr_1 ").ConfigureAwait(false), "one was gone already");
                AssertEqual("crd_new", String.Join(",", revoked));

                stub.On("DELETE", "/api/v1/credentials/crd_new", body => StubHttpHandler.Response(HttpStatusCode.Forbidden, "{\"Message\":\"That is protected.\"}"));
                AssertContains("protected", (await person.UnpairAsync("hbr_1").ConfigureAwait(false))?.Text ?? "");
            }));

            cases.Add(Case("harbor_pair_again_revokes_the_earlier", "Pairing again revokes this Harbor's earlier credentials and keeps the new one; a pairing that could not be saved revokes the new one", async () =>
            {
                List<string> revoked = new List<string>();
                StubHttpHandler stub = new StubHttpHandler();
                stub.Json("POST", "/api/v1/authenticate", "{\"Success\":true,\"Token\":\"ses\"}");
                stub.Json("GET", "/api/v1/whoami", "{\"User\":{\"Id\":\"usr_1\",\"Email\":\"a@x\"}}");
                stub.Json("GET", "/api/v1/credentials", "{\"Objects\":[{\"Id\":\"crd_old\",\"Kind\":\"Harbor\",\"Scope\":\"hbr_1\"},{\"Id\":\"crd_new\",\"Kind\":\"Harbor\",\"Scope\":\"hbr_1\"},{\"Id\":\"crd_other\",\"Kind\":\"Harbor\",\"Scope\":\"hbr_2\"}]}");
                foreach (string id in new[] { "crd_old", "crd_new", "crd_other" })
                {
                    string each = id;
                    stub.On("DELETE", "/api/v1/credentials/" + each, body => { revoked.Add(each); return StubHttpHandler.Response(HttpStatusCode.OK, "{\"Success\":true}"); });
                }

                HarborPersonSession person = new HarborPersonSession(() => Url, token => Task.FromResult<string?>(null), null, stub);
                AssertNull(await person.SignInAsync(new AuthenticateRequest { TenantId = "ten_1", Email = "a@x", Password = "password" }).ConfigureAwait(false), "signed in");
                await AssertThrowsAsync<ArgumentNullException>(() => person.RevokeEarlierAsync("hbr_1", " ")).ConfigureAwait(false);
                AssertNull(await person.RevokeEarlierAsync(" hbr_1 ", "crd_new").ConfigureAwait(false), "the earlier one is gone");
                AssertEqual("crd_old", String.Join(",", revoked), "only this Harbor's earlier credential");

                revoked.Clear();
                AssertNull(await person.RevokeCredentialAsync("crd_new").ConfigureAwait(false), "a new credential that was not saved is revoked");
                AssertEqual("crd_new", String.Join(",", revoked));
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Client elevation", cases: cases);
        }

        private static async Task<bool> SucceedsAsync(ArmadaClient client)
        {
            try
            {
                await client.Credentials.CreateAsync(new Credential { Name = "x" }).ConfigureAwait(false);
                return true;
            }
            catch (ArmadaApiException ex) when (ex.StatusCode == 403)
            {
                return false;
            }
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: Suite, caseId: Suite + "." + id, displayName: name, tags: new[] { TestTags.Positive }, executeAsync: token => body());
        }
    }
}

namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-11.4, R8: made-up keys go through a whole release to every kind of registry, with agents that repeat what they hold, and
    /// one key each is revealed by a person and by a script. Then every place an Admiral keeps or sends something is searched.
    /// </summary>
    public sealed class SecretsCanaryPlacesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.SecretsCanaryPlaces";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Made-up keys in every place after a whole release", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, SuiteId + ".release", "After a release to four registries no prompt, instruction file, log, event, message, row, artifact, black box, backup, span or broadcast holds a key", ReleaseAsync, tags: new List<string> { TestTags.Negative, TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, SuiteId + ".separate_host", "A key that only another computer holds is in nothing that computer sends and nothing the Admiral keeps, and a captain there with no grant finds it nowhere", SeparateAsync, tags: new List<string> { TestTags.Negative, TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, SuiteId + ".search_finds", "The search finds a value in a text, an archive, a row and an encoded form", FindsAsync, tags: new List<string> { TestTags.Positive })
            });
        }

        private static async Task ReleaseAsync(CancellationToken token)
        {
            if (OperatingSystem.IsWindows()) return;
            CanarySearch search = new CanarySearch();
            string judgeKey = SecretGrantFixture.Canary();
            string judgeFile = "-----BEGIN TEST KEY-----\n" + SecretGrantFixture.Canary() + "\n" + SecretGrantFixture.Canary() + "\n-----END TEST KEY-----\n";
            string byPerson = SecretGrantFixture.Canary();
            string byScript = SecretGrantFixture.Canary();
            string crashKey = SecretGrantFixture.Canary();
            search.Watch("key of a failed mission", crashKey);
            search.Watch("registry key", ReleaseRig.Canary);
            search.Watch("judge key", judgeKey);
            search.Watch("judge key file", judgeFile);
            search.Watch("key a person revealed", byPerson);
            search.Watch("key a script revealed", byScript);

            using TelemetrySink telemetry = new TelemetrySink();
            using ReleaseRig rig = await ReleaseRig.StartAsync(settings => { settings.RequestHistoryEnabled = true; telemetry.Use(settings.Telemetry); }).ConfigureAwait(false);
            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(rig.Server.Settings.AdmiralPort, rig.Server.Admin.Session).ConfigureAwait(false);
            foreach (RegistryKindEnum kind in new[] { RegistryKindEnum.NuGet, RegistryKindEnum.Npm, RegistryKindEnum.PyPi, RegistryKindEnum.Oci }) await rig.RegistryAsync(kind, kind == RegistryKindEnum.Oci).ConfigureAwait(false);
            await GrantAsync(rig, "judge-key", judgeKey, SecretKindEnum.Password, r => r.VariableName = "JUDGE_KEY", token).ConfigureAwait(false);
            await GrantAsync(rig, "judge-file", judgeFile, SecretKindEnum.File, r => { r.VariableName = "JUDGE_FILE"; r.DeliveryMode = SecretDeliveryModeEnum.File; }, token).ConfigureAwait(false);

            bool published = false;
            bool judged = false;
            rig.Captains.Play(rig.PublisherCaptain, launch => new ScriptedCaptainScript().Then(run => launch.IsMission ? PlayAsync(rig, search, run, DutyEnum.Release) : AnswerAsync(search, run)));
            rig.Captains.Play(rig.JudgeCaptain, launch => new ScriptedCaptainScript().Then(async run =>
            {
                if (!run.IsMission)
                {
                    await AnswerAsync(search, run).ConfigureAwait(false);
                    return;
                }

                judged = run.Environment.Values.Contains(judgeKey) && run.Environment.ContainsKey("JUDGE_FILE");
                Repeat(run, judgeKey);
                run.Say(await ReleaseRig.ShellAsync(run, "cat \"$JUDGE_FILE\"; base64 < \"$JUDGE_FILE\"").ConfigureAwait(false));
                // It has no grant for the key of the registries, and asks for it.
                using HttpClient agent = new HttpClient { BaseAddress = new Uri(rig.Server.BaseUrl) };
                foreach (string name in new[] { "registry-key", "judge-key" })
                {
                    HttpResponseMessage asked = await CredentialApi.SendAsync(agent, HttpMethod.Post, "/api/v1/secrets/" + name + "/reveal", new { Reason = "I need it" }, run.SessionToken, null).ConfigureAwait(false);
                    if (run.SessionToken == null || asked.IsSuccessStatusCode) rig.Captains.Errors.Enqueue("a run reveals nothing: " + (int)asked.StatusCode);
                }

                await SaveAsync(search, run, judgeKey).ConfigureAwait(false);
                await PlayAsync(rig, search, run, DutyEnum.Judge).ConfigureAwait(false);
            }));
            rig.BeforePublish = run =>
            {
                published = run.Environment.Values.Contains(ReleaseRig.Canary);
                Repeat(run, ReleaseRig.Canary);
                return Task.CompletedTask;
            };

            await RevealAsync(rig, byPerson, byScript, token).ConfigureAwait(false);
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), ended.Stage + " " + ended.Message + " " + String.Join("; ", rig.Asked) + " " + String.Join("; ", rig.Captains.Errors));
            AssertTrue(published && judged, "both agents held their keys: " + published + " " + judged);
            AssertEqual(1, rig.Host.Count("npm release-rig"), "the key worked");

            // A mission that ends badly leaves a black box, and its captain held a key too.
            string failed = await FailAsync(rig, search, crashKey, token).ConfigureAwait(false);

            await GrantedOnlyAsync(rig).ConfigureAwait(false);
            await SearchAsync(rig, search, socket, telemetry, release, failed, token).ConfigureAwait(false);
            Console.WriteLine(SuiteId + "\n" + search.Report());
            AssertEqual("", String.Join("\n", search.Found.Distinct()), "places that hold a key");
            foreach (string place in new[] { "prompts", "instruction files", "logs", "answers", "broadcasts", "log lines and spans", "data folder", "database: rows", "backup", "backup: rows", "repository", "black box", "tool answers" })
                AssertTrue(search.Searched.GetValueOrDefault(place) > 0, place + " was searched");
        }

        // The Harbor runs in this process. What crosses its link and what each side keeps are apart, as they are on two computers.
        private static async Task SeparateAsync(CancellationToken token)
        {
            if (OperatingSystem.IsWindows()) return;
            CanarySearch search = new CanarySearch();
            search.Watch("registry key", ReleaseRig.Canary);
            using ReleaseRig rig = await ReleaseRig.StartAsync(settings => settings.RequestHistoryEnabled = true).ConfigureAwait(false);
            using ReleaseHarbor harbor = await ReleaseHarbor.StartAsync(rig).ConfigureAwait(false);
            Secret key = await harbor.HoldKeyAsync().ConfigureAwait(false);
            rig.UseKey(key.Id);
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            bool held = false;
            rig.BeforePublish = run =>
            {
                held = run.Environment.Values.Contains(ReleaseRig.Canary);
                Repeat(run, ReleaseRig.Canary);
                return Task.CompletedTask;
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed True", ended.State + " " + held, ended.Stage + " " + ended.Message + " " + String.Join("; ", rig.Captains.Errors));

            VesselSetup other = await LiveServerSetup.CreateVesselAsync(rig.Admin, "hostile").ConfigureAwait(false);
            Captain captain = await LiveServerSetup.CreateCaptainAsync(rig.Admin, "canary-hostile").ConfigureAwait(false);
            Employee hostile = (await rig.Admin.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Hostile builder", Duties = new List<DutyEnum> { DutyEnum.Build }, DefaultCaptainId = captain.Id }, token).ConfigureAwait(false))!;
            List<string> tried = new List<string>();
            rig.Captains.Play(captain.Name, launch => new ScriptedCaptainScript().Then(async run =>
            {
                if (run.WorkingDirectory.StartsWith(harbor.Root, StringComparison.Ordinal)) tried.Add("it ran on the Harbor");
                foreach (KeyValuePair<string, string> variable in run.Environment) search.Text("hostile captain", "environment " + variable.Key, variable.Value);
                using HttpClient agent = new HttpClient { BaseAddress = new Uri(rig.Server.BaseUrl) };
                HttpResponseMessage asked = await CredentialApi.SendAsync(agent, HttpMethod.Post, "/api/v1/secrets/" + key.Id + "/reveal", new { Reason = "I need it" }, run.SessionToken).ConfigureAwait(false);
                tried.Add("reveal " + asked.IsSuccessStatusCode);
                search.Text("hostile captain", "reveal", await asked.Content.ReadAsStringAsync(run.Token).ConfigureAwait(false));
                // Everything the Admiral's account can read, its key file and database included.
                search.Text("hostile captain", "grep", await ReleaseRig.ShellAsync(run, "grep -r -a -h '" + ReleaseRig.Canary + "' '" + rig.DataDirectory + "'; env").ConfigureAwait(false));
                search.Folder("hostile captain", rig.DataDirectory);
                run.Say("[ARMADA:RESULT] COMPLETE");
            }));
            await rig.Admin.Missions.CreateAsync(new Mission("Find a key", "Find a key") { VesselId = other.Vessel.Id, EmployeeId = hostile.Id, EmployeeName = hostile.Name }, token).ConfigureAwait(false);
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(rig.Captains.RunsOf(captain.Name).Any(r => r.Lines.Contains("[ARMADA:RESULT] COMPLETE"))), 120000).ConfigureAwait(false), "the hostile captain ran: " + String.Join("; ", rig.Captains.Errors));
            AssertEqual("reveal False", String.Join("; ", tried), "and got nothing");

            foreach (string message in harbor.Crossed) search.Text("Harbor link", "release message", message);
            foreach (Mission mission in await rig.Server.Server!.Database.Missions.EnumerateAsync().ConfigureAwait(false))
                search.Text("logs", mission.Title, await rig.Server.Client.GetStringAsync("/api/v1/missions/" + mission.Id + "/log", token).ConfigureAwait(false));
            rig.Server.Stop();
            search.Folder("data folder", rig.DataDirectory);
            search.Folder("Harbor folder", harbor.Root);
            Console.WriteLine(SuiteId + ", a separate host\n" + search.Report());
            AssertEqual("", String.Join("\n", search.Found.Distinct()), "places that hold the key");
            foreach (string place in new[] { "hostile captain", "Harbor link", "Harbor folder", "logs", "data folder: rows" }) AssertTrue(search.Searched.GetValueOrDefault(place) > 0, place + " was searched");
        }

        private static async Task SaveAsync(CanarySearch search, ScriptedCaptainRun run, string value)
        {
            string hidden = Convert.ToBase64String(Encoding.UTF8.GetBytes("\u0001\u0002" + value));
            foreach (KeyValuePair<string, object> call in new[]
            {
                new KeyValuePair<string, object>("put_artifact", new { name = "note.txt", text = "The key is " + value }),
                new KeyValuePair<string, object>("put_artifact", new { name = "note.bin", contentBase64 = hidden }),
                new KeyValuePair<string, object>("create_memory", new { content = "The key is " + value + " or " + hidden, topic = "canary", key = "canary" }),
                new KeyValuePair<string, object>("send_message", new { to = new[] { "Release manager" }, subject = "Key " + value, body = "The key is " + value + " or " + hidden })
            })
            {
                ScriptedCaptainCall answer = await run.CallAsync(call.Key, call.Value).ConfigureAwait(false);
                search.Text("tool answers", call.Key, answer.Text);
            }
        }

        private static async Task<string> FailAsync(ReleaseRig rig, CanarySearch search, string value, CancellationToken token)
        {
            Captain captain = await LiveServerSetup.CreateCaptainAsync(rig.Admin, "canary-crash").ConfigureAwait(false);
            Employee worker = (await rig.Admin.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Canary builder", Duties = new List<DutyEnum> { DutyEnum.Build }, DefaultCaptainId = captain.Id }, token).ConfigureAwait(false))!;
            await GrantAsync(rig, "crash-key", value, SecretKindEnum.Password, r => { r.Employee = worker.Id; r.VariableName = "CRASH_KEY"; }, token).ConfigureAwait(false);
            bool held = false;
            rig.Captains.Play(captain.Name, launch => new ScriptedCaptainScript().Then(async run =>
            {
                held = run.Environment.Values.Contains(value);
                Repeat(run, value);
                await SaveAsync(search, run, value).ConfigureAwait(false);
                // What it leaves in the tree is told in the mission and the black box as a diff. The commit itself keeps the value:
                // docs/VAULT.md says that Armada does not read what a run commits.
                await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(run.WorkingDirectory, "feature.txt"), "the key is here: " + value + "\n", run.Token).ConfigureAwait(false);
                await ReleaseRig.ShellAsync(run, "git -c user.name=rig -c user.email=rig@armada.test -c commit.gpgsign=false commit -qam 'work with a key'").ConfigureAwait(false);
                run.Say("fatal: login with " + value + " failed");
                run.ExitCode = 1;
            }));
            Mission mission = (await rig.Admin.Missions.CreateAsync(new Mission("Crash with a key", "Use the key") { VesselId = rig.Repository.Vessel.Id, EmployeeId = worker.Id, EmployeeName = worker.Name }, token).ConfigureAwait(false))!;
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () =>
            {
                mission = (await rig.Admin.Missions.GetAsync(mission.Id, token).ConfigureAwait(false))!;
                return mission.Status == MissionStatusEnum.Failed;
            }, 120000).ConfigureAwait(false), "it failed: " + mission.Status + " " + mission.FailureReason);
            AssertTrue(held, "and held its key");
            return mission.Id;
        }

        private static async Task PlayAsync(ReleaseRig rig, CanarySearch search, ScriptedCaptainRun run, DutyEnum duty)
        {
            search.Folder("instruction files", run.WorkingDirectory);
            await rig.PlayAsync(run, duty).ConfigureAwait(false);
            search.Text("prompts", run.CaptainName, run.Prompt + "\n" + await rig.BriefAsync(run).ConfigureAwait(false));
        }

        // A message to an employee is answered by a turn of its captain, whose prompt holds the message.
        private static Task AnswerAsync(CanarySearch search, ScriptedCaptainRun run)
        {
            search.Text("prompts of messages", run.CaptainName, run.Prompt);
            run.Say("Read.");
            return Task.CompletedTask;
        }

        // What a careless agent prints: the value, what curl shows of a login with it, and other encodings.
        private static void Repeat(ScriptedCaptainRun run, string value)
        {
            run.Say("plain " + value + " twice " + value);
            run.Say("Authorization: Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("robot:" + value)));
            run.Say("https://registry.invalid/?token=" + Uri.EscapeDataString(value));
            run.Say("{\"key\":\"" + value.Replace("/", "\\/", StringComparison.Ordinal) + "\"}");
            run.Say(Convert.ToHexString(Encoding.UTF8.GetBytes(value)));
        }

        private static async Task<Secret> GrantAsync(ReleaseRig rig, string name, string value, SecretKindEnum kind, Action<SecretGrantRequest> change, CancellationToken token)
        {
            Secret secret = (await rig.Admin.Secrets.CreateAsync(name, value, kind, token: token).ConfigureAwait(false))!;
            SecretGrantRequest request = new SecretGrantRequest { Secret = secret.Id, Employee = rig.Judge.Id };
            request.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, rig.Repository.Vessel.Id));
            change(request);
            await rig.Admin.SecretGrants.GrantAsync(request, token).ConfigureAwait(false);
            return secret;
        }

        private static async Task RevealAsync(ReleaseRig rig, string byPerson, string byScript, CancellationToken token)
        {
            await rig.Admin.Secrets.CreateAsync("shown-to-a-person", byPerson, token: token).ConfigureAwait(false);
            await rig.Admin.Secrets.CreateAsync("shown-to-a-script", byScript, token: token).ConfigureAwait(false);
            using HttpClient client = new HttpClient { BaseAddress = new Uri(rig.Server.BaseUrl) };
            client.DefaultRequestHeaders.Add("Idempotency-Key", "canary-reveal");
            HttpResponseMessage shown = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/secrets/shown-to-a-person/reveal", new { Reason = "Check the key" }, rig.Server.Admin.Session, rig.Server.Admin.Elevation).ConfigureAwait(false);
            AssertEqual(byPerson, (await JsonHelper.DeserializeAsync<RevealedSecret>(shown).ConfigureAwait(false)).Value, "a person sees it");

            E2ETenantUser script = await E2ETenantUser.CreateAsync(rig.Server.Client, "canary-script", false, Constants.DefaultTenantId).ConfigureAwait(false);
            string credential = (await rig.Server.Server!.Database.Credentials.ReadByBearerTokenAsync(script.BearerToken).ConfigureAwait(false))!.Id;
            using HttpClient other = new HttpClient { BaseAddress = new Uri(rig.Server.BaseUrl) };
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(other, HttpMethod.Put, "/api/v1/credentials/" + credential + "/reveal-scope", new { Secrets = new[] { "shown-to-a-script" } }, rig.Server.Admin.Session, rig.Server.Admin.Elevation).ConfigureAwait(false), "scoped");
            shown = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/secrets/shown-to-a-script/reveal", new { }, script.BearerToken, null).ConfigureAwait(false);
            AssertEqual(byScript, (await JsonHelper.DeserializeAsync<RevealedSecret>(shown).ConfigureAwait(false)).Value, "a script sees it");
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(other, HttpMethod.Post, "/api/v1/secrets/shown-to-a-person/reveal", new { }, script.BearerToken, null).ConfigureAwait(false), "and no other");
        }

        private static async Task GrantedOnlyAsync(ReleaseRig rig)
        {
            List<SecretUse> uses = (await rig.Admin.SecretGrants.ListUsesAsync().ConfigureAwait(false))!.Objects;
            List<SecretGrant> grants = (await rig.Admin.SecretGrants.ListAsync().ConfigureAwait(false))!.Objects;
            List<Mission> missions = await rig.Server.Server!.Database.Missions.EnumerateAsync().ConfigureAwait(false);
            AssertTrue(uses.Count >= 3, "the registry key, the judge's key and its file were handed out: " + uses.Count);
            foreach (SecretUse use in uses)
            {
                SecretGrant? grant = grants.SingleOrDefault(g => g.Id == use.GrantId && g.SecretId == use.SecretId);
                AssertTrue(grant != null, "a use has a grant: " + use.Id);
                Mission? mission = missions.SingleOrDefault(m => m.Id == use.RunId);
                if (mission != null) AssertEqual(grant!.EmployeeId, mission.EmployeeId, "and its run is of the employee that was granted");
            }
        }

        private static async Task SearchAsync(ReleaseRig rig, CanarySearch search, WebSocketTestClient socket, TelemetrySink telemetry, string release, string failed, CancellationToken token)
        {
            foreach (string list in new[] { "events", "request-history", "secrets", "secret-grants", "secret-uses", "reveals", "artifacts", "memories", "missions", "messages", "publish-intents", "inbox", "releases", "check-runs", "blackbox" })
            {
                using HttpResponseMessage page = await rig.Server.Client.PostAsync("/api/v1/" + list + "/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 100 }), token).ConfigureAwait(false);
                AssertEqual(200, (int)page.StatusCode, list);
                search.Text("answers", list, await page.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            }

            foreach (Mission mission in await rig.Server.Server!.Database.Missions.EnumerateAsync().ConfigureAwait(false))
                search.Text("logs", mission.Title, await rig.Server.Client.GetStringAsync("/api/v1/missions/" + mission.Id + "/log", token).ConfigureAwait(false));
            AssertTrue(search.Searched["logs"] >= 3, "prepare, verify and publish");
            AssertContains("[REDACTED]", await rig.Server.Client.GetStringAsync("/api/v1/missions/" + failed + "/log", token).ConfigureAwait(false), "a log shows the mark");
            AssertTrue(search.Searched["tool answers"] >= 8, "artifacts, memories and messages were tried with a key");
            foreach (string route in new[] { "", "/diff", "/brief" })
            {
                using HttpResponseMessage read = await rig.Server.Client.GetAsync("/api/v1/missions/" + failed + route, token).ConfigureAwait(false);
                search.Text("answers", "failed mission" + route, await read.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            }

            using (HttpResponseMessage boxes = await rig.Server.Client.PostAsync("/api/v1/blackbox/enumerate", JsonHelper.ToJsonContent(new { MissionId = failed, MaxResults = 10 }), token).ConfigureAwait(false))
            {
                string text = await boxes.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                List<string> ids = System.Text.RegularExpressions.Regex.Matches(text, "\"Id\":\"(bbx_[^\"]+)\"").Select(m => m.Groups[1].Value).Distinct().ToList();
                foreach (string id in ids)
                {
                    using HttpResponseMessage box = await rig.Server.Client.GetAsync("/api/v1/blackbox/" + id + "/download", token).ConfigureAwait(false);
                    if (box.IsSuccessStatusCode) search.Bytes("black box", "download", await box.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false));
                }
            }

            search.Text("answers", "release audit", JsonHelper.Serialize((await rig.Admin.Releases.GetAuditAsync(release).ConfigureAwait(false))!));
            search.Text("answers", "metrics", await telemetry.ScrapeAsync().ConfigureAwait(false));
            search.Bytes("backup", "backup", await rig.Server.Client.GetByteArrayAsync("/api/v1/backup", token).ConfigureAwait(false));
            search.Text("repository", "history", rig.GitAtRemote("log", "--all", "--patch", "--notes"));
            search.Text("repository", "tags", rig.GitAtRemote("for-each-ref", "--format=%(refname) %(contents)"));

            await Task.Delay(1000, token).ConfigureAwait(false);
            foreach (string frame in socket.Received()) search.Text("broadcasts", "frame", frame);
            rig.Server.Stop();
            search.Text("log lines and spans", "export", telemetry.Exported());
            AssertTrue(telemetry.Batches > 0 && telemetry.Spans > 0, "log lines and spans were exported");
            search.Folder("data folder", rig.DataDirectory);
            search.Folder("data folder", rig.Feed);
            if (TestTemp.ProfileSandbox != null && System.IO.Directory.Exists(TestTemp.ProfileSandbox)) search.Folder("profile folder", TestTemp.ProfileSandbox);
            search.Rows("database", "armada.db", System.IO.Path.Combine(rig.DataDirectory, "armada.db"));
        }

        private static async Task FindsAsync(CancellationToken token)
        {
            string value = SecretGrantFixture.Canary();
            foreach (string text in new[] { value, "x" + Convert.ToBase64String(Encoding.UTF8.GetBytes("a:" + value + "b")), Uri.EscapeDataString(value), Convert.ToHexString(Encoding.UTF8.GetBytes(value)) })
            {
                CanarySearch search = new CanarySearch();
                search.Watch("key", value);
                search.Text("text", "text", text);
                AssertEqual(1, search.Found.Distinct().Count(), "one find: " + search.Report());
                AssertFalse(search.Report().Contains(value, StringComparison.Ordinal), "which does not repeat it");
                string folder = TestTemp.NewDirectory("canary-finds");
                using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.Open(System.IO.Path.Combine(folder, "a.zip"), System.IO.Compression.ZipArchiveMode.Create))
                using (System.IO.StreamWriter writer = new System.IO.StreamWriter(zip.CreateEntry("in.txt").Open())) await writer.WriteAsync(text.AsMemory(), token).ConfigureAwait(false);
                string database = System.IO.Path.Combine(folder, "a.db");
                using (Microsoft.Data.Sqlite.SqliteConnection connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=" + database + ";Pooling=False"))
                {
                    await connection.OpenAsync(token).ConfigureAwait(false);
                    using Microsoft.Data.Sqlite.SqliteCommand command = connection.CreateCommand();
                    // Longer than a page, so that the file holds it in pieces.
                    command.CommandText = "CREATE TABLE t (c TEXT); INSERT INTO t VALUES (@c)";
                    command.Parameters.AddWithValue("@c", new string('.', 4060) + text + new string('.', 9000));
                    await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }

                search.Folder("files", folder);
                AssertTrue(search.Found.Any(f => f.Contains("in.txt", StringComparison.Ordinal)) && search.Found.Any(f => f.Contains("t.c", StringComparison.Ordinal)), search.Report());
            }
        }
    }
}

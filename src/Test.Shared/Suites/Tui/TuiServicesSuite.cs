namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Http;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Client.Socket;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Core.Security;
    using Armada.Tui.Services.Credentials;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui.Bodies;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// TUI services (preferences, credentials, event pump, refresh, status polling, external files) and client
    /// plumbing (query strings, error mapping, paging, socket backoff and reconnect) without a server.
    /// </summary>
    public sealed class TuiServicesSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Services";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "preferences_roundtrip_and_corrupt", "Preferences round-trip; a corrupt file falls back to defaults", () =>
            {
                string dir = Temp();
                try
                {
                    string file = Path.Combine(dir, "tui.json");
                    PreferencesService prefs = new PreferencesService(file);
                    prefs.Load();
                    prefs.UpsertProfile("work", "http://10.0.0.5:7890/");
                    prefs.Current.Theme = Armada.Tui.Theming.ThemeModeEnum.HighContrast;
                    prefs.Table("missions").PageSize = 50;
                    AssertTrue(prefs.Save(), "saved");
                    PreferencesService again = new PreferencesService(file);
                    again.Load();
                    AssertEqual("http://10.0.0.5:7890", again.FindProfile("WORK")!.Url, "profile normalized and case-insensitive");
                    AssertEqual("work", again.Current.ActiveProfile, "active");
                    AssertEqual(50, again.Table("missions").PageSize, "table prefs");
                    AssertFalse(File.ReadAllText(file).Contains("tok_"), "no secrets in preferences");
                    File.WriteAllText(file, "{ not json");
                    PreferencesService broken = new PreferencesService(file);
                    broken.Load();
                    AssertNotNull(broken.LastError, "error recorded");
                    AssertTrue(File.Exists(file + ".bak"), "backup kept");
                    AssertEqual(0, broken.Current.Profiles.Count, "defaults");
                }
                finally { Cleanup(dir); }
            }));

            cases.Add(TuiCase.Sync(Suite, "file_credentials_0600", "The file credential store keeps secrets with mode 0600", () =>
            {
                string dir = Temp();
                try
                {
                    string file = Path.Combine(dir, "sub", "creds.json");
                    FileCredentialStore store = new FileCredentialStore(file);
                    AssertTrue(store.SetAsync("profile:a", "tok_1").GetAwaiter().GetResult(), "set");
                    AssertEqual("tok_1", store.GetAsync("profile:a").GetAwaiter().GetResult(), "get");
                    if (!OperatingSystem.IsWindows())
                    {
                        UnixFileMode mode = File.GetUnixFileMode(file);
                        AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, mode, "0600");
                    }

                    store.DeleteAsync("profile:a").GetAwaiter().GetResult();
                    AssertNull(store.GetAsync("profile:a").GetAwaiter().GetResult(), "deleted");
                    AssertEqual("file", CredentialStoreFactory.Create("file", file).Name, "factory honors file");
                    AssertTrue(CredentialStoreFactory.Create("keychain", file).Name.EndsWith("+file"), "keychain falls back to file");
                }
                finally { Cleanup(dir); }
            }));

            cases.Add(TuiCase.Sync(Suite, "fallback_store", "The fallback store uses the file when the keychain fails", () =>
            {
                string dir = Temp();
                try
                {
                    FailingStore primary = new FailingStore();
                    FileCredentialStore file = new FileCredentialStore(Path.Combine(dir, "c.json"));
                    FallbackCredentialStore store = new FallbackCredentialStore(primary, file);
                    AssertTrue(store.SetAsync("k", "v").GetAwaiter().GetResult(), "stored via fallback");
                    AssertEqual("v", store.GetAsync("k").GetAwaiter().GetResult(), "read via fallback");
                }
                finally { Cleanup(dir); }
            }));

            cases.Add(TuiCase.Sync(Suite, "event_pump_coalesces", "The event pump marshals through the dispatcher and coalesces bursts", () =>
            {
                QueueDispatcher dispatcher = new QueueDispatcher();
                EventPump pump = new EventPump(dispatcher);
                pump.CoalesceMs = 100;
                int each = 0;
                int coalesced = 0;
                pump.Subscribe("mission.", m => each++);
                pump.SubscribeCoalesced("*", () => coalesced++);
                for (int i = 0; i < 20; i++) pump.Inject(ArmadaSocketMessage.Parse("{\"type\":\"mission.changed\",\"data\":{\"id\":\"m" + i + "\"}}")!);
                AssertEqual(0, each, "nothing runs off the loop");
                dispatcher.Drain();
                AssertEqual(20, each, "every message delivered on drain");
                // The coalescing window runs on the real clock (Task.Delay), so wait for the refresh to arrive instead of
                // sleeping a fixed time: a loaded runner can take longer than any fixed sleep. The upper bound only stops a
                // hang; the count assertions are what the case checks.
                AssertTrue(DrainUntil(dispatcher, () => coalesced >= 1, 10000), "the burst's refresh arrived");
                AssertEqual(1, coalesced, "burst coalesced to one refresh");
                pump.Inject(ArmadaSocketMessage.Parse("{\"type\":\"voyage.changed\"}")!);
                AssertTrue(DrainUntil(dispatcher, () => coalesced >= 2, 10000), "the next window's refresh arrived");
                AssertEqual(20, each, "prefix filter");
                AssertEqual(2, coalesced, "next window fires again");
                int reconnects = 0;
                pump.Reconnected += (s, e) => reconnects++;
                pump.InjectReconnect();
                AssertTrue(DrainUntil(dispatcher, () => coalesced >= 3, 10000), "a reconnect reads again what its missed events would have refreshed");
                AssertEqual(1, reconnects, "the reconnect is reported");
                AssertEqual(20, each, "no event is made up");
            }));

            cases.Add(TuiCase.Sync(Suite, "refresh_service", "Auto-refresh intervals, pause, and F5", () =>
            {
                string dir = Temp();
                try
                {
                    PreferencesService prefs = new PreferencesService(Path.Combine(dir, "p.json"));
                    ManualClock clock = new ManualClock();
                    bool paused = false;
                    RefreshService refresh = new RefreshService(prefs, new QueueDispatcher(), clock, () => paused);
                    int runs = 0;
                    refresh.Attach("MissionsScreen", () => runs++);
                    AssertEqual("auto 15s", refresh.StatusText, "default 15s");
                    clock.Advance(TimeSpan.FromSeconds(16));
                    refresh.Tick();
                    AssertEqual(1, runs, "due refresh");
                    paused = true;
                    clock.Advance(TimeSpan.FromSeconds(16));
                    refresh.Tick();
                    AssertEqual(1, runs, "paused while a modal is open");
                    AssertEqual("paused", refresh.StatusText, "paused text");
                    paused = false;
                    refresh.SetInterval(40);
                    AssertEqual(30, refresh.IntervalSeconds, "snapped to an allowed interval");
                    AssertEqual(30, prefs.Current.RefreshIntervals["MissionsScreen"], "persisted per screen");
                    refresh.SetInterval(0);
                    clock.Advance(TimeSpan.FromMinutes(10));
                    refresh.Tick();
                    AssertEqual(1, runs, "off");
                    AssertTrue(refresh.RefreshNow(), "f5");
                    AssertEqual(2, runs, "manual refresh");
                }
                finally { Cleanup(dir); }
            }));

            cases.Add(TuiCase.Async(Suite, "status_poller", "The status poller reads health, jobs, and the inbox", async () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Json("GET", "/api/v1/jobs", "{\"Objects\":[{\"Id\":\"job_1\",\"Name\":\"Import\",\"Status\":\"Running\"},{\"Id\":\"job_2\",\"Name\":\"Old\",\"Status\":\"Succeeded\"}],\"TotalRecords\":2}");
                ArmadaClient client = new ArmadaClient(new ArmadaClientOptions("http://127.0.0.1:9"), stub);
                QueueDispatcher dispatcher = new QueueDispatcher();
                StatusPoller poller = new StatusPoller(() => client, dispatcher);
                await poller.PollAllAsync();
                dispatcher.Drain();
                AssertEqual("healthy", poller.Health?.Status, "health");
                AssertEqual(1, poller.ActiveJobs.Count, "running jobs only");
                AssertEqual(1, poller.Inbox.Count, "inbox");
            }));

            cases.Add(TuiCase.Async(Suite, "status_poller_schedule_uses_monotonic_clock", "The status poller schedules polls on the monotonic clock: a wall-clock jump neither re-fires nor postpones them", async () =>
            {
                // The schedule held DateTime.UtcNow deadlines: a forward jump fired every poll at once and a backward
                // NTP step postponed them all until the clock caught up. Every wall-clock reading here is 10 minutes
                // after the last.
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Json("GET", "/api/v1/jobs", "{\"Objects\":[],\"TotalRecords\":0}");
                ArmadaClient client = new ArmadaClient(new ArmadaClientOptions("http://127.0.0.1:9"), stub);
                QueueDispatcher dispatcher = new QueueDispatcher();
                StatusPoller poller = new StatusPoller(() => client, dispatcher);
                JumpingTimeProvider time = new JumpingTimeProvider();
                poller.Time = time;

                await poller.PollDueAsync();
                AssertEqual(1, stub.CountFor("GET", "/api/v1/status/health"), "first pass polls health");
                AssertEqual(1, stub.CountFor("GET", "/api/v1/jobs"), "first pass polls jobs");
                AssertEqual(1, stub.CountFor("POST", "/api/v1/inbox/enumerate"), "first pass polls the inbox");

                await poller.PollDueAsync();
                AssertEqual(1, stub.CountFor("GET", "/api/v1/status/health"), "nothing is due again right away despite the wall-clock jump");
                AssertEqual(1, stub.CountFor("GET", "/api/v1/jobs"), "jobs not due");
                AssertEqual(1, stub.CountFor("POST", "/api/v1/inbox/enumerate"), "inbox not due");

                time.Advance(TimeSpan.FromSeconds(21));
                await poller.PollDueAsync();
                AssertEqual(2, stub.CountFor("POST", "/api/v1/inbox/enumerate"), "the inbox is due after 20 s of monotonic time");
                AssertEqual(1, stub.CountFor("GET", "/api/v1/status/health"), "health waits for 30 s");

                time.Advance(TimeSpan.FromSeconds(10));
                await poller.PollDueAsync();
                AssertEqual(2, stub.CountFor("GET", "/api/v1/status/health"), "health is due after 30 s");
                AssertEqual(2, stub.CountFor("GET", "/api/v1/jobs"), "idle jobs are due after 30 s");
                dispatcher.Drain();
            }));

            cases.Add(TuiCase.Async(Suite, "client_request_duration_uses_monotonic_clock", "The client's RequestCompleted duration is measured on the monotonic clock, not inflated by a wall-clock jump", async () =>
            {
                // The duration was DateTime.UtcNow - started: a wall-clock jump during a request (sleep/wake, NTP step)
                // inflated it or made it negative. Every wall-clock reading here is 10 minutes after the last.
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                ArmadaClient client = new ArmadaClient(new ArmadaClientOptions("http://127.0.0.1:9"), stub);
                client.Time = new JumpingTimeProvider();
                List<TimeSpan> durations = new List<TimeSpan>();
                client.RequestCompleted += (sender, e) => durations.Add(e.Duration);

                await client.Status.GetHealthAsync();
                AssertEqual(1, durations.Count, "one completed request");
                AssertTrue(durations[0] >= TimeSpan.Zero && durations[0] < TimeSpan.FromMinutes(1), "the duration is the real request time, not the wall-clock jumps: " + durations[0]);
            }));

            cases.Add(TuiCase.Sync(Suite, "external_files", "External service saves and loads files and expands ~", () =>
            {
                string dir = Temp();
                try
                {
                    ExternalService ext = new ExternalService(null);
                    string path = ext.SaveText(Path.Combine(dir, "a", "export.json"), "{}");
                    AssertEqual("{}", System.Text.Encoding.UTF8.GetString(ext.LoadFile(path)), "round trip");
                    AssertTrue(ExternalService.ExpandPath("~/x").StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)), "tilde");
                    string? opened = null;
                    ext.UrlOpener = u => { opened = u; return true; };
                    AssertTrue(ext.OpenUrl("https://github.com/jchristn/Armada"), "open");
                    AssertFalse(ext.OpenUrl("file:///etc/passwd"), "non-http refused");
                    AssertEqual("https://github.com/jchristn/Armada", opened, "opener called");
                }
                finally { Cleanup(dir); }
            }));

            cases.Add(TuiCase.Sync(Suite, "clipboard_osc52", "Copy uses OSC 52 when supported", () =>
            {
                RecordingTerminal terminal = new RecordingTerminal(true);
                ClipboardService clipboard = new ClipboardService(terminal, null, null, new LocalizationService(), () => Armada.Tui.Theming.ThemePalettes.Dark());
                AssertTrue(clipboard.Copy("msn_123", "ID"), "osc52");
                AssertTrue(terminal.Written.Contains("\u001b]52;"), "sequence written");
                AssertEqual("msn_123", clipboard.LastCopied, "last copied");
                FakeModalHost modals = new FakeModalHost();
                ClipboardService fallback = new ClipboardService(new RecordingTerminal(false), modals, null, new LocalizationService(), () => Armada.Tui.Theming.ThemePalettes.Dark());
                AssertFalse(fallback.Copy("x"), "fallback");
                AssertEqual(1, modals.Shown.Count, "manual copy dialog");
            }));

            cases.Add(TuiCase.Sync(Suite, "query_strings", "Query helpers match the dashboard's URL building", () =>
            {
                ArmadaPageQuery page = new ArmadaPageQuery { MaxResults = 25, Skip = 25 }.With("status", "InProgress").With("empty", "");
                AssertEqual("?maxResults=25&skip=25&status=InProgress", ArmadaQueryString.FromPage(page), "buildQuery");
                HistoricalTimelineQuery history = new HistoricalTimelineQuery();
                history.SourceTypes = new List<string> { "request", "event" };
                string hq = ArmadaQueryString.FromObject(history);
                AssertStartsWith("?sourceType=request%2Cevent&", hq, "sourceType first");
                AssertFalse(QueryString.Parse(hq).ContainsKey("postmortemOnly"), "false booleans skipped");
                RequestHistoryQuery req = new RequestHistoryQuery();
                req.Route = "/api/v1/missions";
                req.IsSuccess = false;
                string q = ArmadaQueryString.FromObject(req);
                AssertEqual("/api/v1/missions", QueryString.Get(q, "route"), "route value");
                AssertTrue(q.TrimStart('?').Split('&').Contains("route=/api/v1/missions"), "route keeps slashes (not percent-encoded): " + q);
                AssertEqual("false", QueryString.Get(q, "isSuccess"), "nullable false sent");
                AssertEqual("L3RtcD_CvA", ArmadaQueryString.Base64Url("/tmp?\u00bc"), "base64url without padding");
            }));

            cases.Add(TuiCase.Async(Suite, "error_mapping_and_401", "Errors map to ArmadaApiException with code and request id; 401 raises Unauthorized", async () =>
            {
                StubHttpHandler stub = new StubHttpHandler();
                stub.Json("POST", "/api/v1/vessels/import/discover", "{\"Error\":\"BadRequest\",\"Message\":\"Path is outside the allowed roots\",\"Data\":{\"Code\":\"path_not_allowed\",\"Path\":\"/etc\"}}", System.Net.HttpStatusCode.BadRequest);
                stub.Json("GET", "/api/v1/whoami", "{\"Message\":\"Authentication required\"}", System.Net.HttpStatusCode.Unauthorized);
                ArmadaClient client = new ArmadaClient(new ArmadaClientOptions("http://127.0.0.1:9"), stub);
                int unauthorized = 0;
                client.Unauthorized += (s, e) => unauthorized++;
                try
                {
                    await client.VesselImport.DiscoverAsync(new VesselDiscoveryRequest());
                    throw new AssertionException("expected an exception");
                }
                catch (ArmadaApiException ex)
                {
                    AssertEqual(400, ex.StatusCode, "status");
                    AssertEqual("path_not_allowed", ex.Code, "code");
                    AssertEqual("Path is outside the allowed roots", ex.Message, "message");
                    AssertStartsWith("req_", ex.RequestId, "request id");
                }

                await AssertThrowsAsync<ArmadaApiException>(() => client.Auth.WhoamiAsync());
                AssertEqual(1, unauthorized, "unauthorized hook");
                ArmadaClient unreachable = new ArmadaClient(new ArmadaClientOptions("http://127.0.0.1:1") { TimeoutMs = 2000 });
                try
                {
                    await unreachable.Status.GetHealthAsync();
                    throw new AssertionException("expected transport error");
                }
                catch (ArmadaApiException ex)
                {
                    AssertTrue(ex.IsTransport, "transport");
                }
            }, TestTags.Negative));

            cases.Add(TuiCase.Async(Suite, "paging_helper", "ReadAllAsync walks pages until the last", async () =>
            {
                int calls = 0;
                List<int> all = await ArmadaPaging.ReadAllAsync(new EnumerationQuery { MaxResults = 10 }, (query, ct) =>
                {
                    calls++;
                    return Task.FromResult<EnumerationResult<int>?>(EnumerationResult<int>.Page(query, Enumerable.Range(0, 25).ToList()));
                });
                AssertEqual(25, all.Count, "all rows");
                AssertEqual(3, calls, "three pages");
                PageWindow w = ArmadaPaging.Window(10, 25, 248);
                AssertEqual(226L, w.First, "first");
                AssertEqual(248L, w.Last, "last");
                AssertFalse(w.HasNext, "last page");
            }));

            cases.Add(TuiCase.Sync(Suite, "socket_backoff_and_url", "Socket backoff is 1-30 s with jitter; the URL carries no token", () =>
            {
                AssertEqual(1000, ArmadaSocket.ReconnectDelayMs(0, 0.0), "half of 2 s");
                AssertEqual(2000, ArmadaSocket.ReconnectDelayMs(0, 1.0), "2 s");
                AssertEqual(6000, ArmadaSocket.ReconnectDelayMs(2, 0.5), "doubling");
                AssertEqual(30000, ArmadaSocket.ReconnectDelayMs(10, 1.0), "capped");
                AssertEqual(15000, ArmadaSocket.ReconnectDelayMs(99, 0.0), "clients stay spread at the cap");
                AssertEqual("ws://127.0.0.1:7890/ws", ArmadaSocket.BuildSocketUri("http://127.0.0.1:7890/").ToString(), "ws url");
                AssertEqual("wss://h.example/ws", ArmadaSocket.BuildSocketUri("https://h.example").ToString(), "wss url");
                AssertEqual("wss://h.example/armada/ws", ArmadaSocket.BuildSocketUri("https://h.example/armada/").ToString(), "a path prefix is kept");
                AssertEqual(15, ArmadaEventTypes.Parity.Count + 0, "parity event list (2.0.0 removed the 14 planning and refinement session events)");
                foreach (string type in ArmadaEventTypes.Parity) AssertNotNull(ArmadaEventTypes.PayloadTypeFor(type), type);
            }));

            cases.Add(TuiCase.Sync(Suite, "socket_typed_status_and_command_error", "mission.status_changed status fields and the command.error code parse into typed values", () =>
            {
                ArmadaSocketMessage? changed = ArmadaSocketMessage.Parse("{\"type\":\"mission.status_changed\",\"message\":\"Mission msn_1 moved\",\"data\":{\"entityType\":\"mission\",\"entityId\":\"msn_1\",\"captainId\":\"cpt_1\",\"missionId\":\"msn_1\",\"vesselId\":\"vsl_1\",\"voyageId\":\"vyg_1\",\"status\":\"WorkProduced\",\"previousStatus\":\"InProgress\"},\"timestamp\":\"2026-10-05T00:00:00Z\"}");
                AssertNotNull(changed, "parsed");
                AssertEqual(ArmadaEventTypes.MissionStatusChanged, changed!.Type, "type");
                MissionStatusChangedEvent? payload = changed.GetTypedData() as MissionStatusChangedEvent;
                AssertNotNull(payload, "typed payload");
                AssertEqual("msn_1", payload!.MissionId, "mission id");
                AssertEqual("vyg_1", payload.VoyageId, "voyage id");
                AssertEqual(Armada.Core.Enums.MissionStatusEnum.WorkProduced, payload.MissionStatus, "status");
                AssertEqual(Armada.Core.Enums.MissionStatusEnum.InProgress, payload.PreviousMissionStatus, "previous status");
                MissionStatusChangedEvent? first = ArmadaSocketMessage.Parse("{\"type\":\"mission.status_changed\",\"data\":{\"missionId\":\"msn_2\",\"status\":\"Pending\",\"previousStatus\":null}}")!.GetData<MissionStatusChangedEvent>();
                AssertEqual(Armada.Core.Enums.MissionStatusEnum.Pending, first!.MissionStatus, "first status");
                AssertNull(first.PreviousMissionStatus, "no previous status");

                // The server's own reply type, serialized as the WebSocket hub does (camelCase, string enums).
                System.Text.Json.JsonSerializerOptions hub = new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };
                hub.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
                foreach (Armada.Core.Enums.WebSocketCommandErrorCodeEnum code in Enum.GetValues(typeof(Armada.Core.Enums.WebSocketCommandErrorCodeEnum)))
                {
                    string json = System.Text.Json.JsonSerializer.Serialize(Armada.Server.WebSocket.WebSocketCommandError.Create("get_mission", code, "English text"), hub);
                    CommandErrorMessage? error = CommandErrorMessage.From(ArmadaSocketMessage.Parse(json));
                    AssertNotNull(error, "command.error parsed: " + json);
                    AssertEqual(code, error!.ErrorCode, "code " + code);
                    AssertEqual("get_mission", error.Action, "action");
                    AssertEqual("English text", error.Error, "error text");
                }

                AssertNull(CommandErrorMessage.From(changed), "other message types are not command errors");
                AssertNull(CommandErrorMessage.From(ArmadaSocketMessage.Parse("{\"type\":\"command.error\",\"error\":\"old server\"}"))!.ErrorCode, "no code from an older server");
            }));

            cases.Add(TuiCase.Async(Suite, "socket_reconnects", "The socket subscribes, dispatches typed events, and reconnects with a counter", async () =>
            {
                int attempt = 0;
                ArmadaSocketOptions options = new ArmadaSocketOptions("http://127.0.0.1:7890", () => "tok_1");
                List<int> pauses = new List<int>();
                options.Delay = (ms, ct) => { lock (pauses) pauses.Add(ms); return Task.CompletedTask; };
                options.TransportFactory = () =>
                {
                    int n = Interlocked.Increment(ref attempt);
                    if (n == 2) return new FakeSocketTransport(true);
                    return new FakeSocketTransport(false, "{\"type\":\"conversation.chunk\",\"data\":{\"conversationId\":\"ath_1\",\"turnId\":\"t\",\"delta\":\"Hi\"}}");
                };
                using (ArmadaSocket socket = new ArmadaSocket(options))
                {
                    List<string> deltas = new List<string>();
                    int reconnected = 0;
                    socket.Reconnected += (s, e) => Interlocked.Increment(ref reconnected);
                    socket.On<ConversationDeltaEvent>(ArmadaEventTypes.ConversationChunk, (data, msg) => { lock (deltas) deltas.Add(data?.Delta ?? ""); });
                    socket.Start();
                    AssertTrue(SpinWait.SpinUntil(() => socket.ReconnectCount >= 2, 5000), "reconnected twice");
                    await socket.StopAsync();
                    AssertTrue(reconnected >= 2, "event");
                    lock (pauses) AssertTrue(pauses[0] <= 2000 && pauses[1] >= 2000 && pauses[2] >= 4000, "connections closed at once keep the pauses growing: " + String.Join(", ", pauses.Take(3)));
                    lock (deltas) AssertTrue(deltas.Count >= 2 && deltas.All(d => d == "Hi"), "typed payloads");
                    AssertTrue(FakeSocketTransport.Sent.Any(t => JsonHelper.Deserialize<SocketRouteFrame>(t).Route == "subscribe"), "subscribe sent");
                    AssertTrue(FakeSocketTransport.Connected.Any(h => h.Uri.Query == "" && h.Subprotocols.Contains("armada-token.dG9rXzE")), "the token travels as a subprotocol, not in the URL");
                    AssertTrue(FakeSocketTransport.Connected.All(h => h.Headers[Armada.Core.Constants.ContractHeader] == Armada.Core.Constants.ContractVersion), "the handshake names the contract");
                    AssertFalse(socket.IsConnected, "stopped");
                }
            }));

            cases.Add(TuiCase.Async(Suite, "socket_stops_from_a_handler", "A handler may dispose the socket: it returns, and no event follows", async () =>
            {
                string chunk = "{\"type\":\"conversation.chunk\",\"data\":{\"conversationId\":\"ath_1\",\"turnId\":\"t\",\"delta\":\"Hi\"}}";
                ArmadaSocketOptions options = new ArmadaSocketOptions("http://127.0.0.1:7890", () => "tok_1");
                options.TransportFactory = () => new FakeSocketTransport(false, chunk, chunk);
                ArmadaSocket socket = new ArmadaSocket(options);
                TaskCompletionSource returned = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                int events = 0;
                socket.On<ConversationDeltaEvent>(ArmadaEventTypes.ConversationChunk, (data, msg) =>
                {
                    Interlocked.Increment(ref events);
                    socket.Dispose();
                    returned.TrySetResult();
                });
                socket.Start();
                await returned.Task.WaitAsync(TimeSpan.FromSeconds(10));
                await Task.Delay(50);
                AssertEqual(1, events, "events after the stop");
                AssertFalse(socket.IsConnected, "stopped");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI services and client plumbing", cases: cases);
        }

        private static bool DrainUntil(QueueDispatcher dispatcher, Func<bool> condition, int timeoutMs)
        {
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < timeoutMs)
            {
                dispatcher.Drain();
                if (condition()) return true;
                Thread.Sleep(5);
            }

            dispatcher.Drain();
            return condition();
        }

        private static string Temp()
        {
            string dir = Path.Combine(Path.GetTempPath(), "armada-tui-svc-" + Guid.NewGuid().ToString("N").Substring(0, 10));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void Cleanup(string dir)
        {
            try { Directory.Delete(dir, true); } catch (Exception) { }
        }
    }
}

namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Text.Json.Nodes;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Canned Ask Armada server state for TUI tests: threads, messages, proposals, tracked work, captains, and the
    /// routes the Ask screen calls, plus builders for scripted <c>ask.*</c> socket events. Responses are serialized
    /// with the client's JSON options (PascalCase, string enums), like the real server.
    /// </summary>
    public sealed class AskFixtures
    {
        #region Public-Members

        /// <summary>
        /// Stub handler (signed-in server plus the Ask routes).
        /// </summary>
        public StubHttpHandler Stub { get; }

        /// <summary>
        /// Threads returned by enumerate.
        /// </summary>
        public List<Conversation> Threads { get; } = new List<Conversation>();

        /// <summary>
        /// Messages per thread.
        /// </summary>
        public Dictionary<string, List<ConversationMessage>> Messages { get; } = new Dictionary<string, List<ConversationMessage>>(StringComparer.Ordinal);

        /// <summary>
        /// Tracked work per thread.
        /// </summary>
        public Dictionary<string, List<TrackedWork>> Work { get; } = new Dictionary<string, List<TrackedWork>>(StringComparer.Ordinal);

        /// <summary>
        /// Pending proposals per thread.
        /// </summary>
        public Dictionary<string, List<Proposal>> Pending { get; } = new Dictionary<string, List<Proposal>>(StringComparer.Ordinal);

        /// <summary>
        /// Tool calls per message id, served by the message tool call enumeration.
        /// </summary>
        public Dictionary<string, List<ConversationToolCall>> ToolCalls { get; } = new Dictionary<string, List<ConversationToolCall>>(StringComparer.Ordinal);

        /// <summary>
        /// Captains.
        /// </summary>
        public List<Captain> Captains { get; } = new List<Captain>();

        /// <summary>
        /// Older pages served for BeforeSequence requests (thread id to messages).
        /// </summary>
        public Dictionary<string, List<ConversationMessage>> OlderPages { get; } = new Dictionary<string, List<ConversationMessage>>(StringComparer.Ordinal);

        /// <summary>
        /// HasMore flag for the newest page per thread.
        /// </summary>
        public Dictionary<string, bool> HasMore { get; } = new Dictionary<string, bool>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Build a stub with one captain and the Ask routes.
        /// </summary>
        public AskFixtures()
        {
            Stub = TuiFixtures.SignedInServer();
            Captain c = new Captain();
            c.Id = "cpt_1";
            c.Name = "claude-1";
            c.Runtime = AgentRuntimeEnum.ClaudeCode;
            Captains.Add(c);
            Stub.On("GET", "/api/v1/captains", body => Ok(Page(Captains)));
            Stub.On("GET", "/api/v1/captains/cpt_1/tools", body => Ok("{\"CaptainId\":\"cpt_1\",\"CaptainName\":\"claude-1\",\"Runtime\":\"ClaudeCode\",\"ArmadaToolCount\":0}"));
            Stub.On("GET", "/api/v1/conversations/actions", body => Ok("[]"));
            Stub.On("POST", "/api/v1/conversations/enumerate", body => Ok(Page(Threads)));
            Stub.On("POST", "/api/v1/conversations", body =>
            {
                Conversation t = Thread("ath_new", "New conversation");
                t.CaptainId = "cpt_1";
                Threads.Insert(0, t);
                return StubHttpHandler.Response(HttpStatusCode.Created, ArmadaJson.Serialize(t));
            });
            Stub.On("GET", "/api/v1/vessels", body => Ok(Page(new List<Vessel> { Vessel("vsl_b", "Beta"), Vessel("vsl_a", "Alpha") })));
            Stub.On("GET", "/api/v1/pipelines", body => Ok(Page(new List<Pipeline>())));
            Stub.On("POST", "/api/v1/fleet-actions/enumerate", body => Ok("{\"Success\":true,\"MaxResults\":500,\"TotalRecords\":1,\"Objects\":[{\"Id\":\"fa_1\",\"Name\":\"Bump deps\"}]}"));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Serve a snapshot's mission and target rows from the paged work row routes (the snapshot itself is serialized
        /// with counts only). Call again with a newer snapshot to change what the routes return.
        /// </summary>
        /// <param name="conversationId">Thread ID.</param>
        /// <param name="workId">Tracked work ID.</param>
        /// <param name="snapshot">Snapshot whose rows to serve.</param>
        /// <returns>The snapshot.</returns>
        public TrackedWorkSnapshot ServeWorkRows(string conversationId, string workId, TrackedWorkSnapshot snapshot)
        {
            string key = conversationId + "/" + workId;
            _MissionRows[key] = snapshot.Missions.ToList();
            _TargetRows[key] = snapshot.Targets.ToList();
            Stub.On("POST", "/api/v1/conversations/" + conversationId + "/work/" + workId + "/missions/enumerate", body => Ok(Page(_MissionRows.TryGetValue(key, out List<TrackedWorkMissionSnapshot>? m) ? m : new List<TrackedWorkMissionSnapshot>())));
            Stub.On("POST", "/api/v1/conversations/" + conversationId + "/work/" + workId + "/targets/enumerate", body => Ok(Page(_TargetRows.TryGetValue(key, out List<TrackedWorkTargetSnapshot>? t) ? t : new List<TrackedWorkTargetSnapshot>())));
            return snapshot;
        }

        /// <summary>
        /// Add tool calls to a message: sets its ToolCallCount and serves the calls from the paged tool call route.
        /// </summary>
        /// <param name="message">Message (ConversationId and Id set).</param>
        /// <param name="calls">Tool calls.</param>
        /// <returns>The message.</returns>
        public ConversationMessage SetToolCalls(ConversationMessage message, params ConversationToolCall[] calls)
        {
            List<ConversationToolCall> list = ToolCalls.TryGetValue(message.Id, out List<ConversationToolCall>? existing) ? existing : new List<ConversationToolCall>();
            list.AddRange(calls);
            foreach (ConversationToolCall call in list)
            {
                call.MessageId = message.Id;
                call.ConversationId = message.ConversationId;
            }

            ToolCalls[message.Id] = list;
            message.ToolCallCount = list.Count;
            Stub.On("POST", "/api/v1/conversations/" + message.ConversationId + "/tool-calls/enumerate", body => Ok(Page(ToolCalls.TryGetValue(JsonHelper.Deserialize<ConversationToolCallQuery>(body).MessageId ?? "", out List<ConversationToolCall>? c) ? c : new List<ConversationToolCall>())));
            return message;
        }

        /// <summary>
        /// Add a thread with messages and register its routes.
        /// </summary>
        /// <param name="thread">Thread.</param>
        /// <param name="messages">Newest page.</param>
        /// <returns>This.</returns>
        public AskFixtures AddThread(Conversation thread, params ConversationMessage[] messages)
        {
            Threads.Add(thread);
            Messages[thread.Id] = messages.ToList();
            string id = thread.Id;
            Stub.On("GET", "/api/v1/conversations/" + id, body =>
            {
                ConversationDetail detail = new ConversationDetail();
                detail.Conversation = Threads.First(t => t.Id == id);
                detail.TrackedWorkCount = Work.TryGetValue(id, out List<TrackedWork>? w) ? w.Count : 0;
                detail.PendingProposalCount = Pending.TryGetValue(id, out List<Proposal>? p) ? p.Count : 0;
                return Ok(ArmadaJson.Serialize(detail));
            });
            Stub.On("POST", "/api/v1/conversations/" + id + "/work/enumerate", body => Ok(Page(Work.TryGetValue(id, out List<TrackedWork>? w) ? w : new List<TrackedWork>())));
            Stub.On("POST", "/api/v1/conversations/" + id + "/proposals/enumerate", body => Ok(Page(Pending.TryGetValue(id, out List<Proposal>? p) ? p : new List<Proposal>())));
            Stub.On("POST", "/api/v1/conversations/" + id + "/messages/enumerate", body =>
            {
                bool older = JsonHelper.Deserialize<ConversationMessageEnumerateQuery>(body).BeforeSequence.HasValue;
                ConversationMessagePage page = new ConversationMessagePage();
                if (older)
                {
                    page.Messages = OlderPages.TryGetValue(id, out List<ConversationMessage>? o) ? o : new List<ConversationMessage>();
                    page.HasMore = false;
                }
                else
                {
                    page.Messages = Messages[id];
                    page.HasMore = HasMore.TryGetValue(id, out bool more) && more;
                }

                return Ok(ArmadaJson.Serialize(page));
            });
            Stub.On("POST", "/api/v1/conversations/" + id + "/read", body => Ok("{}"));
            Stub.On("POST", "/api/v1/conversations/" + id + "/messages", body => StubHttpHandler.Response(HttpStatusCode.Accepted, "{\"MessageId\":\"amg_sent\",\"TurnId\":\"atn_1\"}"));
            Stub.On("POST", "/api/v1/conversations/" + id + "/cancel", body => Ok("{}"));
            Stub.On("POST", "/api/v1/conversations/" + id + "/summarize", body => StubHttpHandler.Response(HttpStatusCode.Accepted, "{}"));
            Stub.On("PUT", "/api/v1/conversations/" + id, body =>
            {
                Conversation t = Threads.First(x => x.Id == id);
                ConversationUpdateRequest patch = JsonHelper.Deserialize<ConversationUpdateRequest>(body);
                if (patch.Title != null) t.Title = patch.Title;
                if (patch.Pinned.HasValue) t.Pinned = patch.Pinned.Value;
                if (patch.Archived.HasValue) t.Archived = patch.Archived.Value;
                if (JsonShape.TopLevelProperty(body, "CaptainId") != null) t.CaptainId = patch.CaptainId;
                return Ok(ArmadaJson.Serialize(t));
            });
            Stub.On("DELETE", "/api/v1/conversations/" + id, body =>
            {
                Threads.RemoveAll(x => x.Id == id);
                return StubHttpHandler.Response(HttpStatusCode.NoContent, "");
            });
            return this;
        }

        /// <summary>
        /// Serve approve and reject for a proposal, returning it with the decided status.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <returns>This.</returns>
        public AskFixtures Decisions(Proposal proposal)
        {
            string path = "/api/v1/conversations/" + proposal.ConversationId + "/proposals/" + proposal.Id;
            Stub.On("POST", path + "/approve", body =>
            {
                Proposal p = Proposal(proposal.Id, proposal.ConversationId, proposal.ToolName, ProposalStatusEnum.Executed);
                p.ResultText = "{\"VoyageId\":\"vyg_1\"}";
                p.ExecutedUtc = DateTime.UtcNow;
                return Ok(ArmadaJson.Serialize(p));
            });
            Stub.On("POST", path + "/reject", body => Ok(ArmadaJson.Serialize(Proposal(proposal.Id, proposal.ConversationId, proposal.ToolName, ProposalStatusEnum.Rejected))));
            return this;
        }

        /// <summary>
        /// A thread.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="title">Title.</param>
        /// <returns>Thread.</returns>
        public static Conversation Thread(string id, string title)
        {
            Conversation t = new Conversation();
            t.Id = id;
            t.Title = title;
            t.CaptainId = "cpt_1";
            t.LastMessageUtc = DateTime.UtcNow.AddMinutes(-5);
            return t;
        }

        /// <summary>
        /// A message.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="conversationId">Thread.</param>
        /// <param name="sequence">Sequence.</param>
        /// <param name="role">Role.</param>
        /// <param name="kind">Kind.</param>
        /// <param name="text">Text.</param>
        /// <returns>Message.</returns>
        public static ConversationMessage Message(string id, string conversationId, int sequence, ConversationMessageRoleEnum role, ConversationMessageKindEnum kind, string text)
        {
            ConversationMessage m = new ConversationMessage();
            m.Id = id;
            m.ConversationId = conversationId;
            m.Sequence = sequence;
            m.Role = role;
            m.Kind = kind;
            m.ContentText = text;
            m.CreatedUtc = DateTime.UtcNow.AddMinutes(-1);
            return m;
        }

        /// <summary>
        /// A proposal.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="conversationId">Thread.</param>
        /// <param name="tool">Tool.</param>
        /// <param name="status">Status.</param>
        /// <returns>Proposal.</returns>
        public static Proposal Proposal(string id, string conversationId, string tool, ProposalStatusEnum status)
        {
            Proposal p = new Proposal();
            p.Id = id;
            p.ConversationId = conversationId;
            p.ToolName = tool;
            p.ArgumentsText = "{\"title\":\"Fix tables\",\"vesselId\":\"vsl_a\",\"missions\":[{\"title\":\"Fix tables\",\"description\":\"Fix tables\"}]}";
            p.SummaryText = "Dispatch voyage \"Fix tables\" to Alpha (1 mission)";
            p.Status = status;
            p.ExpiresUtc = status == ProposalStatusEnum.Pending ? DateTime.UtcNow.AddMinutes(59) : (DateTime?)null;
            return p;
        }

        /// <summary>
        /// A voyage snapshot with missions in the given statuses.
        /// </summary>
        /// <param name="workId">Tracked work id.</param>
        /// <param name="conversationId">Thread.</param>
        /// <param name="status">Voyage status.</param>
        /// <param name="active">Still active.</param>
        /// <param name="missionStatuses">Mission statuses.</param>
        /// <returns>Snapshot.</returns>
        public static TrackedWorkSnapshot VoyageSnapshot(string workId, string conversationId, string status, bool active, params string[] missionStatuses)
        {
            TrackedWorkSnapshot s = new TrackedWorkSnapshot();
            s.TrackedWorkId = workId;
            s.ConversationId = conversationId;
            s.EntityType = TrackedEntityTypeEnum.Voyage;
            s.EntityId = "vyg_1";
            s.Title = "Fix tables";
            s.Status = status;
            s.State = active ? TrackedWorkStateEnum.Active : TrackedWorkStateEnum.Succeeded;
            s.CapturedUtc = DateTime.UtcNow;
            int i = 0;
            foreach (string ms in missionStatuses)
            {
                i++;
                TrackedWorkMissionSnapshot m = new TrackedWorkMissionSnapshot();
                m.Id = "msn_" + i;
                m.Title = "Mission " + i;
                m.Status = ms;
                m.CaptainName = "claude-2";
                m.BranchName = "armada/claude-2/msn_" + i;
                if (ms == "Landed") m.LandingOutcome = "Landed";
                if (ms == "Failed") m.FailureReason = "Tests failed";
                if (i == 1) m.PrUrl = "https://example.com/pr/1";
                s.Missions.Add(m);
                s.Counts[ms] = s.Counts.TryGetValue(ms, out int c) ? c + 1 : 1;
            }

            s.MissionCount = s.Missions.Count;
            s.TotalCount = s.Missions.Count;
            return s;
        }

        /// <summary>
        /// A scripted socket message.
        /// </summary>
        /// <param name="type">Event type.</param>
        /// <param name="data">Payload object (serialized with the client's options).</param>
        /// <returns>Message.</returns>
        public static ArmadaSocketMessage Event(string type, object data)
        {
            JsonObject root = new JsonObject();
            root["type"] = type;
            root["data"] = JsonNode.Parse(ArmadaJson.Serialize(data));
            return ArmadaSocketMessage.Parse(root.ToJsonString())!;
        }

        /// <summary>
        /// A scripted socket message from raw payload JSON.
        /// </summary>
        /// <param name="type">Event type.</param>
        /// <param name="json">Payload JSON.</param>
        /// <returns>Message.</returns>
        public static ArmadaSocketMessage EventJson(string type, string json)
        {
            return ArmadaSocketMessage.Parse("{\"type\":\"" + type + "\",\"data\":" + json + "}")!;
        }

        #endregion

        #region Private-Methods

        private readonly Dictionary<string, List<TrackedWorkMissionSnapshot>> _MissionRows = new Dictionary<string, List<TrackedWorkMissionSnapshot>>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<TrackedWorkTargetSnapshot>> _TargetRows = new Dictionary<string, List<TrackedWorkTargetSnapshot>>(StringComparer.Ordinal);

        private static System.Net.Http.HttpResponseMessage Ok(string json)
        {
            return StubHttpHandler.Response(HttpStatusCode.OK, json);
        }

        private static string Page<T>(List<T> items)
        {
            EnumerationResult<T> r = new EnumerationResult<T>();
            r.Objects = items;
            r.MaxResults = 50;
            r.TotalRecords = items.Count;
            return ArmadaJson.Serialize(r);
        }

        private static Vessel Vessel(string id, string name)
        {
            Vessel v = new Vessel();
            v.Id = id;
            v.Name = name;
            return v;
        }

        #endregion
    }
}

namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Sockets;
    using System.Threading;
    using System.Threading.Tasks;
    using Voltaic.A2A;

    /// <summary>
    /// An agent outside Armada for the tests of remote employees: Voltaic's own A2A server on a free loopback port, in the
    /// test process. What it answers is set per test; it records what it was sent and what was cancelled.
    /// </summary>
    public sealed class StandInRemoteAgent : IA2AAgentHandler, IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Base URL, such as http://127.0.0.1:port.
        /// </summary>
        public string BaseUrl { get; }

        /// <summary>
        /// The server.
        /// </summary>
        public A2AHttpServer Server { get; }

        /// <summary>
        /// The text it answers with; null answers with no text.
        /// </summary>
        public string? AnswerText { get; set; } = "Looks fine.";

        /// <summary>
        /// A data part it adds, or null.
        /// </summary>
        public object? AnswerData { get; set; } = null;

        /// <summary>
        /// Whether it never finishes a task.
        /// </summary>
        public bool Hang { get; set; } = false;

        /// <summary>
        /// Whether it fails every task.
        /// </summary>
        public bool Fail { get; set; } = false;

        /// <summary>
        /// What it does with a request before it accepts it, or null.
        /// </summary>
        public Func<A2ARequestContext, Task>? BeforeAccepting { get; set; } = null;

        /// <summary>
        /// The texts it was sent.
        /// </summary>
        public ConcurrentQueue<string> Received { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// The authorization headers it was sent.
        /// </summary>
        public ConcurrentQueue<string> Authorizations { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// The traceparent headers it was sent.
        /// </summary>
        public ConcurrentQueue<string> Traces { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// The tasks it was told to cancel, or that were cancelled while it worked.
        /// </summary>
        public ConcurrentQueue<string> Cancelled { get; } = new ConcurrentQueue<string>();

        #endregion

        #region Constructors-and-Factories

        private StandInRemoteAgent(int port, AgentCard card)
        {
            BaseUrl = "http://127.0.0.1:" + port;
            foreach (AgentInterface face in card.SupportedInterfaces) face.Url = BaseUrl + "/a2a";
            Server = new A2AHttpServer("127.0.0.1", port, card, this, null, "/a2a");
            Server.AuthenticationHandler = request =>
            {
                string? trace = request.Headers["traceparent"];
                if (!String.IsNullOrEmpty(trace)) Traces.Enqueue(trace);
                string? header = request.Headers["Authorization"];
                if (!String.IsNullOrEmpty(header)) Authorizations.Enqueue(header);
                return Task.FromResult(new Voltaic.Core.AuthenticationResult { IsAuthenticated = true, Principal = "caller" });
            };
        }

        /// <summary>
        /// Start an agent with a card.
        /// </summary>
        /// <param name="name">Card name.</param>
        /// <param name="streaming">Whether the card says it streams.</param>
        /// <returns>The running agent.</returns>
        public static async Task<StandInRemoteAgent> StartAsync(string name, bool streaming = false)
        {
            StandInRemoteAgent agent = new StandInRemoteAgent(FreePort(), Card(name, streaming));
            await agent.Server.StartAsync().ConfigureAwait(false);
            return agent;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// A card with one skill and both bindings.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="streaming">Whether it streams.</param>
        /// <returns>The card.</returns>
        public static AgentCard Card(string name, bool streaming)
        {
            return new AgentCard
            {
                Name = name,
                Description = "An outside reviewer.",
                Version = "1.0.0",
                SupportedInterfaces = new List<AgentInterface> { new AgentInterface { Url = "http://placeholder/a2a", ProtocolBinding = "JSONRPC" } },
                Capabilities = new AgentCapabilities { Streaming = streaming },
                DefaultInputModes = new List<string> { "text/plain" },
                DefaultOutputModes = new List<string> { "text/plain", "application/json" },
                Skills = new List<AgentSkill> { new AgentSkill { Id = "review", Name = "Review", Description = "Reviews a change.", Tags = new List<string> { "review" } } }
            };
        }

        /// <summary>
        /// Serve another card, at this agent's own address.
        /// </summary>
        /// <param name="card">The card.</param>
        public void Use(AgentCard card)
        {
            ArgumentNullException.ThrowIfNull(card);
            foreach (AgentInterface face in card.SupportedInterfaces) face.Url = BaseUrl + "/a2a";
            Server.AgentCard = card;
        }

        /// <summary>
        /// A card at this agent's own address, before it is signed or served.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="streaming">Whether it streams.</param>
        /// <returns>The card.</returns>
        public AgentCard Own(string name, bool streaming = false)
        {
            AgentCard card = Card(name, streaming);
            foreach (AgentInterface face in card.SupportedInterfaces) face.Url = BaseUrl + "/a2a";
            return card;
        }

        /// <inheritdoc />
        public async Task ExecuteAsync(A2ARequestContext context, A2AAgentEventQueue eventQueue, CancellationToken token)
        {
            foreach (Part part in context.Message.Parts) if (part.Text != null) Received.Enqueue(part.Text);
            if (BeforeAccepting != null) await BeforeAccepting(context).ConfigureAwait(false);
            A2ATaskUpdater updater = new A2ATaskUpdater(eventQueue, context.TaskId, context.ContextId);
            await updater.SubmitAsync(token: token).ConfigureAwait(false);
            await updater.StartAsync(token: token).ConfigureAwait(false);
            if (Hang)
            {
                try
                {
                    await Task.Delay(Timeout.Infinite, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    Cancelled.Enqueue(context.TaskId);
                }

                return;
            }

            List<Part> parts = new List<Part>();
            if (AnswerText != null) parts.Add(Part.FromText(AnswerText));
            if (AnswerData != null) parts.Add(Part.FromData(AnswerData));
            Message answer = new Message { Role = Role.Agent, MessageId = Guid.NewGuid().ToString("N"), Parts = parts, TaskId = context.TaskId, ContextId = context.ContextId };
            if (Fail) await updater.FailAsync(answer, token).ConfigureAwait(false);
            else await updater.CompleteAsync(answer, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task CancelAsync(A2ARequestContext context, A2AAgentEventQueue eventQueue, CancellationToken token)
        {
            Cancelled.Enqueue(context.TaskId);
            A2ATaskUpdater updater = new A2ATaskUpdater(eventQueue, context.TaskId, context.ContextId);
            await updater.CancelAsync(token: token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            try { Server.Stop(); } catch (Exception) { }
            Server.Dispose();
        }

        #endregion

        #region Private-Methods

        private static int FreePort()
        {
            TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }

        #endregion
    }
}

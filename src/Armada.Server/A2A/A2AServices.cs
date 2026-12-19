namespace Armada.Server.A2A
{
    using System;
    using Armada.Core.Database;
    using Armada.Core.Services;
    using Armada.Server.Ask;
    using SyslogLogging;

    /// <summary>
    /// What the handlers of the A2A binding share.
    /// </summary>
    internal sealed class A2AServices
    {
        internal A2AServices(DatabaseDriver database, AgentTaskService tasks, ArmadaA2ATaskStore store, A2ACallers callers, A2AFollowers followers, ProposalDecisions? decisions, IA2APeerAuthenticator peers, A2AFileParts files, LoggingModule logging)
        {
            Database = database ?? throw new ArgumentNullException(nameof(database));
            Tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
            Store = store ?? throw new ArgumentNullException(nameof(store));
            Callers = callers ?? throw new ArgumentNullException(nameof(callers));
            Followers = followers ?? throw new ArgumentNullException(nameof(followers));
            Decisions = decisions;
            Peers = peers ?? throw new ArgumentNullException(nameof(peers));
            Files = files ?? throw new ArgumentNullException(nameof(files));
            Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        internal DatabaseDriver Database { get; }

        internal AgentTaskService Tasks { get; }

        internal ArmadaA2ATaskStore Store { get; }

        internal A2ACallers Callers { get; }

        internal A2AFollowers Followers { get; }

        internal ProposalDecisions? Decisions { get; }

        internal A2AFileParts Files { get; }

        internal LoggingModule Logging { get; }

        internal IA2APeerAuthenticator Peers { get; }
    }
}

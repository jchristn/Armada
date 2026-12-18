namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Telemetry of what was decided and by which route, on the Armada meter (AG-2.43): authority decisions, proposals,
    /// approvals, reveals, elevations and answers to the inbox. No id, name or reason becomes a label.
    /// </summary>
    public static class DecisionTelemetry
    {
        /// <summary>
        /// Outcome of a proposal that expired or no longer fitted what it was about.
        /// </summary>
        public const string Stale = "stale";

        private const string _Denied = "denied";
        private static readonly double[] _WaitBounds = { 1, 5, 15, 60, 300, 900, 3600, 14400, 43200, 86400, 259200, 604800 };
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Authority = _Meter.CreateCounter<long>("armada.authority.decisions.total", null, "Authority decisions by result, class of act and actor");
        private static readonly Counter<long> _Proposals = _Meter.CreateCounter<long>("armada.proposals.total", null, "Proposals by how they ended");
        private static readonly Histogram<double> _ProposalWait = CreateWait("armada.proposals.wait", "Time from a proposal to its end");
        private static readonly Counter<long> _Approvals = _Meter.CreateCounter<long>("armada.approvals.total", null, "Approvals by what was approved and the route it came by");
        private static readonly Counter<long> _Reveals = _Meter.CreateCounter<long>("armada.reveals.total", null, "Attempts to read a stored value back");
        private static readonly Counter<long> _Elevations = _Meter.CreateCounter<long>("armada.elevations.total", null, "Attempts to elevate a session");
        private static readonly Counter<long> _Attention = _Meter.CreateCounter<long>("armada.attention.items.total", null, "Items a person answered");
        private static readonly Histogram<double> _AttentionWait = CreateWait("armada.attention.wait", "Time an item waited for a person");

        /// <summary>
        /// Count an authority decision about a call. A preview decides nothing and is not counted.
        /// </summary>
        /// <param name="outcome">Outcome.</param>
        /// <param name="actionClass">Class of the act, or null when it declares none.</param>
        /// <param name="caller">Who called.</param>
        public static void Decided(AuthorityOutcomeEnum outcome, ToolActionClassEnum? actionClass, AuthorityCallerEnum caller)
        {
            string actor = caller == AuthorityCallerEnum.Employee ? "employee"
                : caller == AuthorityCallerEnum.Person || caller == AuthorityCallerEnum.Harness || caller == AuthorityCallerEnum.Personal ? "person"
                : TelemetryLabel.Other;
            _Authority.Add(1, new TagList { { "result", TelemetryLabel.Of<AuthorityOutcomeEnum>(outcome) }, { "class", TelemetryLabel.Of(actionClass) }, { "actor", actor } });
        }

        /// <summary>
        /// A manager took a request of its team on.
        /// </summary>
        /// <param name="actionClass">Class of the act.</param>
        /// <param name="createdUtc">When the employee asked (UTC).</param>
        /// <param name="nowUtc">Now (UTC).</param>
        public static void TakenOn(ToolActionClassEnum? actionClass, DateTime createdUtc, DateTime nowUtc)
        {
            _Authority.Add(1, new TagList { { "result", "taken_on" }, { "class", TelemetryLabel.Of(actionClass) }, { "actor", "employee" } });
            TimeSpan waited = nowUtc - UtcClock.ToUtc(createdUtc);
            ProposalEnded("approved", waited < TimeSpan.Zero ? TimeSpan.Zero : waited);
        }

        /// <summary>
        /// Count an answered item: the answer, and for a proposal or an approval that as well.
        /// </summary>
        /// <param name="attention">The answer.</param>
        /// <exception cref="ArgumentNullException">Thrown when attention is null.</exception>
        public static void Answered(AttentionEvent attention)
        {
            ArgumentNullException.ThrowIfNull(attention);
            if (attention.Class != AttentionClassEnum.Answer) return;
            TimeSpan? waited = attention.WaitedMs.HasValue ? TimeSpan.FromMilliseconds(attention.WaitedMs.Value) : null;
            if (attention.ItemKind == AttentionItemKindEnum.Proposal)
                ProposalEnded(attention.Act == AttentionActEnum.Approved ? "approved" : attention.Act == AttentionActEnum.Rejected ? _Denied : TelemetryLabel.Other, waited);

            string kind = KindOf(attention.ItemKind);
            if (attention.Act == AttentionActEnum.Approved && attention.ItemKind != AttentionItemKindEnum.ModelAlert)
            {
                string via = attention.CredentialKind == CredentialKindEnum.Session || attention.CredentialKind == CredentialKindEnum.Harness
                    ? TelemetryLabel.Of(attention.CredentialKind) : TelemetryLabel.Other;
                _Approvals.Add(1, new TagList { { "kind", kind }, { "via", via } });
            }

            // An answer that came through a person's harness took none of the person's attention.
            if (!attention.CountsAsAttention) return;
            TagList tags = new TagList { { "kind", kind }, { "outcome", TelemetryLabel.Of<AttentionActEnum>(attention.Act) } };
            _Attention.Add(1, tags);
            if (waited.HasValue) _AttentionWait.Record(waited.Value.TotalSeconds, tags);
        }

        /// <summary>
        /// Count a proposal that went stale: nobody answered in time, or what it was about changed.
        /// </summary>
        /// <param name="createdUtc">When it was made.</param>
        /// <param name="nowUtc">Current time.</param>
        public static void ProposalStale(DateTime createdUtc, DateTime nowUtc)
        {
            TimeSpan waited = nowUtc - UtcClock.ToUtc(createdUtc);
            ProposalEnded(Stale, waited < TimeSpan.Zero ? TimeSpan.Zero : waited);
        }

        /// <summary>
        /// Count an attempt to read a credential back.
        /// </summary>
        /// <param name="caller">Kind of credential the caller used.</param>
        /// <param name="outcome">How it ended.</param>
        public static void CredentialReveal(CredentialKindEnum? caller, RevealOutcomeEnum outcome)
        {
            string via = caller == CredentialKindEnum.Session ? "session" : caller.HasValue ? "token" : TelemetryLabel.Other;
            _Reveals.Add(1, new TagList { { "what", "credential" }, { "via", via }, { "outcome", TelemetryLabel.Of<RevealOutcomeEnum>(outcome) } });
        }

        /// <summary>
        /// Count an attempt to reveal a secret of the vault (AG-4.2).
        /// </summary>
        /// <param name="caller">Kind of credential the caller used.</param>
        /// <param name="outcome">How it ended.</param>
        public static void SecretReveal(CredentialKindEnum? caller, RevealOutcomeEnum outcome)
        {
            string via = caller == CredentialKindEnum.Session ? "session" : caller.HasValue ? "token" : TelemetryLabel.Other;
            _Reveals.Add(1, new TagList { { "what", "secret" }, { "via", via }, { "outcome", TelemetryLabel.Of<RevealOutcomeEnum>(outcome) } });
        }

        /// <summary>
        /// Count an attempt to elevate a session.
        /// </summary>
        /// <param name="client">Client of the session, or null.</param>
        /// <param name="issued">Whether the session was elevated.</param>
        public static void Elevation(CredentialClientEnum? client, bool issued)
        {
            _Elevations.Add(1, new TagList { { "client", TelemetryLabel.Of(client) }, { "outcome", issued ? "issued" : "refused" } });
        }

        /// <summary>
        /// The label of a kind of inbox item.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>The label, or <see cref="TelemetryLabel.Other"/>.</returns>
        public static string KindOf(AttentionItemKindEnum kind)
        {
            return kind == AttentionItemKindEnum.CliPermission ? "command" : TelemetryLabel.Of<AttentionItemKindEnum>(kind);
        }

        private static void ProposalEnded(string outcome, TimeSpan? waited)
        {
            TagList tags = new TagList { { "outcome", outcome } };
            _Proposals.Add(1, tags);
            if (waited.HasValue) _ProposalWait.Record(waited.Value.TotalSeconds, tags);
        }

        private static Histogram<double> CreateWait(string name, string description)
        {
            return _Meter.CreateHistogram<double>(name, "s", description, null, new InstrumentAdvice<double> { HistogramBucketBoundaries = _WaitBounds });
        }
    }
}

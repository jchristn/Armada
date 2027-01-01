namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// The members of an <c>Executives</c> settings update that the caller actually sent. Omitted members keep their current
    /// values, so a client that does not know the captains for conversations never clears them. Numbers are clamped by the
    /// settings setters.
    /// </summary>
    public sealed class ExecutiveSettingsPatch
    {
        #region Public-Members

        /// <summary>History window in messages, when sent.</summary>
        public int? HistoryTurns { get; set; }

        /// <summary>Tracker interval in seconds, when sent.</summary>
        public int? TrackerIntervalSeconds { get; set; }

        /// <summary>Milestone narration switch, when sent.</summary>
        public bool? NarrateMilestones { get; set; }

        /// <summary>Result report switch, when sent.</summary>
        public bool? ReportResultsOnCompletion { get; set; }

        /// <summary>Narration timeout in seconds, when sent.</summary>
        public int? NarrationTimeoutSeconds { get; set; }

        /// <summary>Turn timeout in minutes, when sent.</summary>
        public int? TurnTimeoutMinutes { get; set; }

        /// <summary>Session resume switch, when sent.</summary>
        public bool? ResumeSessions { get; set; }

        /// <summary>Captains for conversations, when sent (replaces the list; an empty list clears it).</summary>
        public List<EmployeeCaptainPriority>? CaptainPriorities { get; set; }

        /// <summary>What a turn does when no listed captain is free, when sent.</summary>
        public EmployeePriorityExhaustionEnum? PriorityExhaustion { get; set; }

        #endregion

        #region Public-Methods

        /// <summary>Return a copy of <paramref name="current"/> with every sent member applied; current is not changed.</summary>
        /// <param name="current">Current settings.</param>
        /// <returns>The merged settings.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="current"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when PriorityExhaustion is a number that names no value.</exception>
        public ExecutiveSettings ApplyTo(ExecutiveSettings current)
        {
            ArgumentNullException.ThrowIfNull(current);
            if (PriorityExhaustion.HasValue && !Enum.IsDefined(PriorityExhaustion.Value))
                throw new ArgumentException("Executives.PriorityExhaustion must be Wait or UseEligibleCaptain.", nameof(PriorityExhaustion));
            return new ExecutiveSettings
            {
                HistoryTurns = HistoryTurns ?? current.HistoryTurns,
                TrackerIntervalSeconds = TrackerIntervalSeconds ?? current.TrackerIntervalSeconds,
                NarrateMilestones = NarrateMilestones ?? current.NarrateMilestones,
                ReportResultsOnCompletion = ReportResultsOnCompletion ?? current.ReportResultsOnCompletion,
                NarrationTimeoutSeconds = NarrationTimeoutSeconds ?? current.NarrationTimeoutSeconds,
                TurnTimeoutMinutes = TurnTimeoutMinutes ?? current.TurnTimeoutMinutes,
                ResumeSessions = ResumeSessions ?? current.ResumeSessions,
                CaptainPriorities = (CaptainPriorities ?? current.CaptainPriorities).ToList(),
                PriorityExhaustion = PriorityExhaustion ?? current.PriorityExhaustion
            };
        }

        #endregion
    }
}

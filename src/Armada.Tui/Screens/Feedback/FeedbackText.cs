namespace Armada.Tui.Screens.Feedback
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// How findings, disputes and escalations read. Each of the three has a sign of its own (<c>#</c>, <c>&lt;&gt;</c> and
    /// <c>^</c>), so that they are told apart without colour. English text is returned for the caller to translate where a
    /// member says so. Thread-safe (stateless).
    /// </summary>
    public static class FeedbackText
    {
        #region Public-Members

        /// <summary>
        /// Sign of a finding.
        /// </summary>
        public const string FindingSign = "#";

        /// <summary>
        /// Sign of a dispute.
        /// </summary>
        public const string DisputeSign = "<>";

        /// <summary>
        /// Sign of an escalation.
        /// </summary>
        public const string EscalationSign = "^";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Where a finding stands, in English.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Text for the catalog.</returns>
        public static string State(FindingStateEnum state)
        {
            switch (state)
            {
                case FindingStateEnum.Open: return "Waits for an answer";
                case FindingStateEnum.Answered: return "Waits for a check";
                case FindingStateEnum.Reopened: return "Reopened";
                case FindingStateEnum.Disputed: return "In dispute";
                default: return "Settled";
            }
        }

        /// <summary>
        /// Severity of a finding's state.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Severity.</returns>
        public static StatusSeverityEnum Severity(FindingStateEnum state)
        {
            switch (state)
            {
                case FindingStateEnum.Closed: return StatusSeverityEnum.Success;
                case FindingStateEnum.Answered: return StatusSeverityEnum.Running;
                default: return StatusSeverityEnum.Warning;
            }
        }

        /// <summary>
        /// What a finding came to, in English: who won when it was argued, else its answer, else its state.
        /// </summary>
        /// <param name="finding">Finding.</param>
        /// <returns>Text for the catalog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="finding"/> is null.</exception>
        public static string Outcome(Finding finding)
        {
            ArgumentNullException.ThrowIfNull(finding);
            if (finding.DisputeUpheld.HasValue) return finding.DisputeUpheld.Value ? "The finding stands" : "The finding is dropped";
            return finding.Disposition == null || finding.State == FindingStateEnum.Disputed ? State(finding.State) : Disposition(finding.Disposition);
        }

        /// <summary>
        /// What became of a finding, in English.
        /// </summary>
        /// <param name="disposition">Disposition, or null.</param>
        /// <returns>Text for the catalog.</returns>
        public static string Disposition(FindingDispositionEnum? disposition)
        {
            switch (disposition)
            {
                case FindingDispositionEnum.Fixed: return "Fixed";
                case FindingDispositionEnum.Rejected: return "Rejected";
                case FindingDispositionEnum.Deferred: return "Put off";
                case FindingDispositionEnum.Duplicate: return "Already reported";
                default: return "Nothing yet";
            }
        }

        /// <summary>
        /// What a finding is about, in English.
        /// </summary>
        /// <param name="subject">Subject.</param>
        /// <returns>Text for the catalog.</returns>
        public static string Subject(FindingSubjectKindEnum subject)
        {
            switch (subject)
            {
                case FindingSubjectKindEnum.Plan: return "The plan";
                case FindingSubjectKindEnum.Specification: return "The specification";
                case FindingSubjectKindEnum.Instructions: return "Its instructions";
                case FindingSubjectKindEnum.Report: return "A report";
                case FindingSubjectKindEnum.Release: return "A release";
                default: return "A change";
            }
        }

        /// <summary>
        /// How much a finding weighs, in English.
        /// </summary>
        /// <param name="severity">Severity.</param>
        /// <returns>Text for the catalog.</returns>
        public static string Weight(HandoffFindingSeverityEnum severity)
        {
            switch (severity)
            {
                case HandoffFindingSeverityEnum.Blocking: return "Blocks the work";
                case HandoffFindingSeverityEnum.NonBlocking: return "Does not block";
                default: return "Not said";
            }
        }

        /// <summary>
        /// What was decided in a dispute, in English.
        /// </summary>
        /// <param name="decision">Decision, or null.</param>
        /// <returns>Text for the catalog.</returns>
        public static string Decision(DisputeDecisionEnum? decision)
        {
            switch (decision)
            {
                case DisputeDecisionEnum.Uphold: return "The finding stands";
                case DisputeDecisionEnum.Overrule: return "The finding is dropped";
                case DisputeDecisionEnum.AmendPlan: return "Change the plan";
                case DisputeDecisionEnum.AmendSpecification: return "Change the specification";
                case DisputeDecisionEnum.Escalate: return "Passed up";
                default: return "Not decided";
            }
        }

        /// <summary>
        /// The level a question or a dispute waits at, in English.
        /// </summary>
        /// <param name="level">Level.</param>
        /// <returns>Text for the catalog.</returns>
        public static string Level(EscalationLevelEnum level)
        {
            return level == EscalationLevelEnum.Manager ? "A manager" : level == EscalationLevelEnum.Executive ? "An executive" : "A person";
        }

        /// <summary>
        /// Where a dispute stands, in English.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Text for the catalog.</returns>
        public static string State(DisputeStateEnum state)
        {
            return state == DisputeStateEnum.Open ? "Waits for a decision" : state == DisputeStateEnum.Decided ? "Decided" : "No longer needed";
        }

        /// <summary>
        /// Where an escalation stands, in English.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Text for the catalog.</returns>
        public static string State(EscalationStateEnum state)
        {
            return state == EscalationStateEnum.Open ? "Waits for an answer" : state == EscalationStateEnum.Answered ? "Answered" : "No longer needed";
        }

        /// <summary>
        /// Where a consult stands, in English.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Text for the catalog.</returns>
        public static string State(ConsultStateEnum state)
        {
            switch (state)
            {
                case ConsultStateEnum.Queued: return "Waits to start";
                case ConsultStateEnum.Running: return "Being answered";
                case ConsultStateEnum.Answered: return "Answered";
                case ConsultStateEnum.Unanswered: return "Ran out of time";
                case ConsultStateEnum.Failed: return "Failed";
                default: return "Cancelled";
            }
        }

        /// <summary>
        /// Severity of a consult's state.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Severity.</returns>
        public static StatusSeverityEnum Severity(ConsultStateEnum state)
        {
            switch (state)
            {
                case ConsultStateEnum.Answered: return StatusSeverityEnum.Success;
                case ConsultStateEnum.Running: return StatusSeverityEnum.Running;
                case ConsultStateEnum.Failed: return StatusSeverityEnum.Error;
                case ConsultStateEnum.Unanswered: return StatusSeverityEnum.Warning;
                default: return StatusSeverityEnum.Info;
            }
        }

        /// <summary>
        /// Where a message thread stands, in English.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Text for the catalog.</returns>
        public static string State(MessageThreadStateEnum state)
        {
            return state == MessageThreadStateEnum.Open ? "Open" : state == MessageThreadStateEnum.Frozen ? "On hold" : "Closed";
        }

        /// <summary>
        /// What happened at a step of a finding, in English.
        /// </summary>
        /// <param name="step">Step.</param>
        /// <returns>Text for the catalog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="step"/> is null.</exception>
        public static string Act(FindingEvent step)
        {
            ArgumentNullException.ThrowIfNull(step);
            switch (step.Act)
            {
                case FindingActEnum.Filed: return "Raised";
                case FindingActEnum.Disposed: return Disposition(step.Disposition);
                case FindingActEnum.Verified: return "Answer accepted";
                case FindingActEnum.Reopened: return "Answer not accepted";
                case FindingActEnum.Decided: return "Dispute decided";
                case FindingActEnum.AmendmentStarted: return "Plan changes";
                case FindingActEnum.AmendmentRefused: return "Plan not changed";
                default: return "Passed up";
            }
        }

        /// <summary>
        /// What happened at a step of an escalation, in English.
        /// </summary>
        /// <param name="step">Step.</param>
        /// <returns>Text for the catalog.</returns>
        public static string Step(EscalationStepEnum step)
        {
            switch (step)
            {
                case EscalationStepEnum.Raised: return "Asked";
                case EscalationStepEnum.RaisedAgain: return "Asked again";
                case EscalationStepEnum.SkippedLevel: return "Level skipped";
                case EscalationStepEnum.PassedUp: return "Passed up";
                case EscalationStepEnum.TimedOut: return "Nobody answered";
                case EscalationStepEnum.Answered: return "Answered";
                default: return "No longer needed";
            }
        }

        /// <summary>
        /// Who a question or a dispute waits for: an employee by name, or a person.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="holderEmployeeId">Employee that holds it, or null for a person.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static string Holder(TuiContext context, string? holderEmployeeId)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Names.Employee(holderEmployeeId) ?? context.Loc.T("A person");
        }

        /// <summary>
        /// Who did something: the stored name, the employee, the person, or a person nobody named.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="name">Name stored with the record, or null.</param>
        /// <param name="employeeId">Employee, or null.</param>
        /// <param name="userId">Person, or null.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static string Who(TuiContext context, string? name, string? employeeId, string? userId)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!String.IsNullOrWhiteSpace(name)) return name;
            return context.Names.Employee(employeeId) ?? context.Names.Person(userId) ?? context.Loc.T("A person");
        }

        /// <summary>
        /// Who a finding is for, or nobody.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="finding">Finding.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Addressee(TuiContext context, Finding finding)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(finding);
            if (String.IsNullOrEmpty(finding.AddresseeEmployeeId) && String.IsNullOrEmpty(finding.AddresseeUserId) && String.IsNullOrEmpty(finding.AddresseeEmployeeName)) return context.Loc.T("Nobody");
            return Who(context, finding.AddresseeEmployeeName, finding.AddresseeEmployeeId, finding.AddresseeUserId);
        }

        #endregion
    }
}

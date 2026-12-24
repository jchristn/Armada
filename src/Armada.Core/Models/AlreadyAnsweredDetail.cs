namespace Armada.Core.Models
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;

    /// <summary>
    /// Who answered an item of Needs You first, what they answered and when. It is the Data of a refused second answer.
    /// </summary>
    public class AlreadyAnsweredDetail
    {
        /// <summary>
        /// Code of the refusal.
        /// </summary>
        public const string ErrorCode = "AlreadyAnswered";

        /// <summary>
        /// The code when what the question was based on moved, so that it waits no longer.
        /// </summary>
        public const string StaleCode = "Stale";

        /// <summary>
        /// Refusal code: AlreadyAnswered, or DisputeDecided for a dispute decided over its own route.
        /// </summary>
        public string Code { get; set; } = ErrorCode;

        /// <summary>
        /// With the code Stale: what moved since the question was asked, so that nobody's answer counts. Otherwise null.
        /// </summary>
        public string? Moved { get; set; } = null;

        /// <summary>
        /// The answer, such as Approved or the label of the chosen option. Null when the record does not keep it.
        /// </summary>
        public string? Answer { get; set; } = null;

        /// <summary>
        /// The person who answered, or null when an employee did.
        /// </summary>
        public string? AnsweredByUserId { get; set; } = null;

        /// <summary>
        /// The employee that answered, or null when a person did.
        /// </summary>
        public string? AnsweredByEmployeeId { get; set; } = null;

        /// <summary>
        /// Who answered: a person, an employee, or Armada itself when no person is recorded (Server).
        /// </summary>
        public AnswererKindEnum? AnsweredByKind { get; set; } = null;

        /// <summary>
        /// Name of who answered, or null when it is not known any more.
        /// </summary>
        public string? AnsweredByName { get; set; } = null;

        /// <summary>
        /// When it was answered.
        /// </summary>
        public DateTime? AnsweredUtc { get; set; } = null;

        /// <summary>
        /// The same in one sentence, for a client that shows the message as it is.
        /// </summary>
        /// <param name="callerUserId">Who reads it, so that a person's own answer from another device is named as theirs.</param>
        /// <returns>The sentence.</returns>
        public string ToMessage(string? callerUserId)
        {
            if (Code == StaleCode) return "This question is out of date. " + (Moved ?? "What it was based on has moved.") + " Nothing was applied.";
            bool own = AnsweredByUserId != null && String.Equals(AnsweredByUserId, callerUserId, StringComparison.Ordinal);
            string who = own ? "You" : AnsweredByName ?? (AnsweredByKind == AnswererKindEnum.Server ? "Armada, with no person recorded," : "Somebody else");
            string when = AnsweredUtc == null ? String.Empty : " on " + AnsweredUtc.Value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
            return who + " already answered this" + when + (String.IsNullOrEmpty(Answer) ? "." : ": " + Answer.TrimEnd('.') + ".");
        }
    }
}

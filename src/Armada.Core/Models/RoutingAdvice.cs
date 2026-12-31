namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// What a dispatch did because the text of a mission asks for work of another duty. Returned by the dispatch responses and
    /// the previews only; never stored. It never holds text of the mission.
    /// </summary>
    public class RoutingAdvice
    {
        #region Public-Members

        /// <summary>
        /// Most entries a dispatch answer holds.
        /// </summary>
        public const int MaxAdvice = 50;

        /// <summary>
        /// Whether the work was rerouted, or only warned about.
        /// </summary>
        public RoutingAdviceActionEnum Action { get; set; } = RoutingAdviceActionEnum.Warned;

        /// <summary>
        /// The rule that matched, for example <c>operate.images</c>.
        /// </summary>
        public string RuleId { get; set; } = "";

        /// <summary>
        /// The new mission (msn_ prefix), or null in a preview.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Name of the employee that would have done the work, or does it when Action is Warned. Null when nobody would.
        /// </summary>
        public string? FromEmployee { get; set; } = null;

        /// <summary>
        /// The duty it would have done the work under, or does.
        /// </summary>
        public DutyEnum? FromDuty { get; set; } = null;

        /// <summary>
        /// Name of the better employee, or null when nobody holds the duty or the work belongs to no dispatch.
        /// </summary>
        public string? ToEmployee { get; set; } = null;

        /// <summary>
        /// Id of the better employee (emp_ prefix), or null.
        /// </summary>
        public string? ToEmployeeId { get; set; } = null;

        /// <summary>
        /// The duty the text asks for, or null.
        /// </summary>
        public DutyEnum? ToDuty { get; set; } = null;

        /// <summary>
        /// Name of the employee that reviews the rerouted work in a second stage, or null without one.
        /// </summary>
        public string? ReviewEmployee { get; set; } = null;

        /// <summary>
        /// Why, in one sentence.
        /// </summary>
        public string Reason { get; set; } = "";

        /// <summary>
        /// What happened and what to do about it, for people.
        /// </summary>
        public string Message { get; set; } = "";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public RoutingAdvice()
        {
        }

        #endregion
    }
}

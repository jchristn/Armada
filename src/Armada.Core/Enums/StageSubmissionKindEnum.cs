namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a stage submitted through a submit tool (archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md RS-6.2).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StageSubmissionKindEnum
    {
        /// <summary>
        /// An Architect plan (<c>armada_submit_plan</c>).
        /// </summary>
        Plan,

        /// <summary>
        /// A Judge verdict (<c>armada_submit_verdict</c>).
        /// </summary>
        Verdict,

        /// <summary>
        /// A Worker, Test Engineer, Linter, Usability Engineer or Product Manager result (<c>armada_submit_result</c>).
        /// </summary>
        Result,

        /// <summary>
        /// A Research report (<c>armada_submit_report</c>, AG-6.13).
        /// </summary>
        Report,

        /// <summary>
        /// A Triage decision (<c>armada_submit_triage</c>, AG-6.13).
        /// </summary>
        Triage,

        /// <summary>
        /// A release (<c>armada_submit_release</c>, AG-8.10).
        /// </summary>
        Release
    }
}

namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Who is working now, on this flow of control. Rows written inside <see cref="Armada.Core.Services.WorkContext"/>
    /// take from it what neither the row nor its mission says.
    /// </summary>
    public sealed class WorkAttribution : AttributedRecord
    {
        #region Public-Members

        /// <summary>
        /// Turn the work belongs to (trn_), or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Run token the work runs under (rtk_), or null.
        /// </summary>
        public string? RunTokenId { get; set; } = null;

        /// <summary>
        /// Mission whose run does the work (msn_), or null. A row about another mission keeps that mission's attribution.
        /// </summary>
        public string? MissionId { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// What a caller's identity says about the work it starts.
        /// </summary>
        /// <param name="caller">Authenticated caller.</param>
        /// <returns>The attribution.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="caller"/> is null.</exception>
        public static WorkAttribution Of(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return new WorkAttribution
            {
                EmployeeId = caller.EmployeeId,
                LineageId = caller.LineageId,
                TurnId = caller.TurnId,
                RunTokenId = caller.RunTokenId,
                MissionId = String.IsNullOrEmpty(caller.EmployeeId) ? null : caller.MissionId,
                Duty = String.IsNullOrEmpty(caller.TurnId) ? null : DutyEnum.General,
                TriggerKind = String.IsNullOrEmpty(caller.EmployeeId) ? WorkTriggerKindEnum.Person : WorkTriggerKindEnum.Employee
            };
        }

        #endregion
    }
}

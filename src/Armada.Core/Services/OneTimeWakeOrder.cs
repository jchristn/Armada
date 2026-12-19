namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A one-time wake belongs to no standing order. The scheduler and the desk read an order, so a one-time wake is shown to
    /// them as an order that is never stored and has no id.
    /// </summary>
    internal static class OneTimeWakeOrder
    {
        private const int _MaxTitle = 80;

        /// <summary>
        /// The order a one-time wake stands for.
        /// </summary>
        /// <param name="wake">The wake.</param>
        /// <returns>The order, with an empty id and the wake as its last one.</returns>
        /// <exception cref="ArgumentNullException">Thrown when wake is null.</exception>
        internal static StandingOrder Of(Wake wake)
        {
            ArgumentNullException.ThrowIfNull(wake);
            string note = (wake.Note ?? "").Trim();
            string first = note.Split('\n')[0].Trim();
            return new StandingOrder
            {
                Id = String.Empty,
                TenantId = wake.TenantId,
                EmployeeId = wake.EmployeeId,
                State = StandingOrderStateEnum.Active,
                RequestedByUserId = wake.RequestedByUserId,
                LastWakeId = wake.Id,
                Definition = new StandingOrderDefinition
                {
                    Title = first.Length <= _MaxTitle ? first : first.Substring(0, _MaxTitle - 3) + "...",
                    Objective = note,
                    Action = StandingOrderActionEnum.Wake,
                    CatchUp = WakeCatchUpEnum.RunOnce
                },
                CreatedUtc = wake.AskedUtc ?? wake.CreatedUtc
            };
        }
    }
}

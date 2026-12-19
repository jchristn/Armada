namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Who reads what a one-time wake says. A wake asked for in a person's conversation carries what was said there, so only
    /// that person, those who may change the employee, and the employee itself in that conversation or in the turn of the wake read it. Everybody
    /// else who sees the employee sees that it waits and when.
    /// </summary>
    internal static class OneTimeWakePrivacy
    {
        /// <summary>
        /// The wake as the caller may read it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="wake">The wake. It is changed.</param>
        /// <param name="employee">Its employee, or null when it is gone.</param>
        /// <returns>The same wake.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or wake is null.</exception>
        internal static Wake For(AuthContext caller, Wake wake, Employee? employee)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(wake);
            if (String.IsNullOrEmpty(wake.ConversationId) || MayRead(caller, wake, employee)) return wake;
            wake.IsPrivate = true;
            wake.Note = null;
            wake.Condition = null;
            wake.ConversationId = null;
            if (wake.State == WakeStateEnum.Ended) wake.Summary = null;
            return wake;
        }

        private static bool MayRead(AuthContext caller, Wake wake, Employee? employee)
        {
            if (String.IsNullOrEmpty(caller.EmployeeId)) return StandingOrderService.MayAnswer(caller, OneTimeWakeOrder.Of(wake), employee);
            if (!String.Equals(caller.EmployeeId, wake.EmployeeId, StringComparison.Ordinal)) return false;
            return String.Equals(caller.ConversationId, wake.ConversationId, StringComparison.Ordinal)
                || !String.IsNullOrEmpty(caller.TurnId) && String.Equals(caller.TurnId, wake.TurnId, StringComparison.Ordinal);
        }
    }
}

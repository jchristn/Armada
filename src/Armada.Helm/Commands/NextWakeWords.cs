namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Organization;

    /// <summary>
    /// When an employee wakes by itself next and why, or that nothing wakes it, for <c>employee show</c>,
    /// <c>executive show</c> and <c>org tree</c>. Plain text, not markup. Thread-safe: no state.
    /// </summary>
    internal static class NextWakeWords
    {
        /// <summary>
        /// One line.
        /// </summary>
        /// <param name="next">What the server says.</param>
        /// <returns>Text.</returns>
        internal static string Of(NextWake next)
        {
            ArgumentNullException.ThrowIfNull(next);
            if (next.Frozen) return "A freeze holds it, so nothing wakes it.";
            if (!next.DueUtc.HasValue) return OneTimeWakeText.Asleep(next);
            return "Wakes " + ListNotes.When(next.DueUtc) + (next.Source == WakeSourceEnum.Once ? ", for a one-time wake." : next.Source == WakeSourceEnum.Chat && String.IsNullOrEmpty(next.Title) ? ", for messages in a chat channel." : String.IsNullOrEmpty(next.Title) ? "." : ", for: " + next.Title);
        }

        /// <summary>
        /// Its drafts and paused orders with how to start them, or an empty text.
        /// </summary>
        /// <param name="next">What the server says.</param>
        /// <returns>Text.</returns>
        internal static string Idle(NextWake next)
        {
            ArgumentNullException.ThrowIfNull(next);
            List<string> parts = new List<string>();
            if (next.Drafts > 0) parts.Add(Count(next.Drafts) + " not started");
            if (next.Paused > 0) parts.Add(Count(next.Paused) + " paused");
            return parts.Count == 0 ? "" : "Standing orders: " + String.Join(", ", parts) + ". See them with: armada order list --employee " + next.EmployeeId;
        }

        private static string Count(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}

namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// What wakes an employee next, and one-time wakes, in the words the dashboard uses. Thread-safe: no state.
    /// </summary>
    public static class OneTimeWakeText
    {
        /// <summary>
        /// Where a wake stands or how it ended, in a word or two. One that was cancelled before its time says so.
        /// </summary>
        /// <param name="wake">Wake.</param>
        /// <returns>English label.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the wake is null.</exception>
        public static string Outcome(Wake wake)
        {
            ArgumentNullException.ThrowIfNull(wake);
            if (wake.State == WakeStateEnum.Waiting) return "Waiting";
            return Cancelled(wake) ? "Cancelled" : WakeText.Outcome(wake.Outcome);
        }

        /// <summary>
        /// Whether somebody cancelled a one-time wake: it ended before its time came.
        /// </summary>
        /// <param name="wake">Wake.</param>
        /// <returns>True when it was cancelled.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the wake is null.</exception>
        public static bool Cancelled(Wake wake)
        {
            ArgumentNullException.ThrowIfNull(wake);
            return wake.IsOnce && wake.Outcome == WakeOutcomeEnum.Skipped && wake.StartedUtc == null && wake.EndedUtc < wake.DueUtc;
        }

        /// <summary>
        /// When an employee wakes by itself next and why, or that nothing wakes it.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="next">What the server says.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Next(TuiContext context, NextWake next)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);
            ITextLocalizer loc = context.Loc;
            if (next.Frozen) return loc.T("A freeze holds it, so nothing wakes it.");
            if (!next.DueUtc.HasValue) return loc.T(Asleep(next));
            string when = WakeText.Until(context, next.DueUtc);
            if (next.Source == WakeSourceEnum.Once) return loc.T("Wakes {{when}}, for a one-time wake", LocalizationArgs.Of("when", when));
            if (next.Source == WakeSourceEnum.Chat && String.IsNullOrEmpty(next.Title)) return loc.T("Wakes {{when}}, for messages in a chat channel", LocalizationArgs.Of("when", when));
            return String.IsNullOrEmpty(next.Title) ? loc.T("Wakes {{when}}", LocalizationArgs.Of("when", when)) : loc.T("Wakes {{when}}, for {{order}}", LocalizationArgs.Of("when", when, "order", next.Title));
        }

        /// <summary>
        /// What wakes an employee that has no wake with a time.
        /// </summary>
        /// <param name="next">What the server says.</param>
        /// <returns>English catalog text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public static string Asleep(NextWake next)
        {
            ArgumentNullException.ThrowIfNull(next);
            if (next.Channels > 0) return next.Triggers > 0 ? "It wakes when a trigger fires or somebody writes in a channel it listens to." : "It wakes when somebody writes in a channel it listens to.";
            return next.Triggers > 0 ? "It wakes only when a trigger fires." : "Nothing wakes it. It works only when somebody asks.";
        }

        /// <summary>
        /// The name of a wake that belongs to no standing order.
        /// </summary>
        /// <param name="wake">Wake.</param>
        /// <returns>English catalog text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public static string Title(Wake wake)
        {
            ArgumentNullException.ThrowIfNull(wake);
            return wake.IsListening ? "Messages in a chat channel" : "One-time wake";
        }

        /// <summary>
        /// What could wake an employee but does not yet: its drafts and paused orders.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="next">What the server says.</param>
        /// <returns>Translated text, empty when there are none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Idle(ITextLocalizer loc, NextWake next)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(next);
            List<string> parts = new List<string>();
            if (next.Drafts > 0) parts.Add(loc.T("{count, plural, one {# standing order is a draft and has not started.} other {# standing orders are drafts and have not started.}}", LocalizationArgs.Of("count", next.Drafts)));
            if (next.Paused > 0) parts.Add(loc.T("{count, plural, one {# standing order is paused.} other {# standing orders are paused.}}", LocalizationArgs.Of("count", next.Paused)));
            return String.Join(" ", parts);
        }

        /// <summary>
        /// The note of a one-time wake, or why it is not shown.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="wake">Wake.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Note(ITextLocalizer loc, Wake wake)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(wake);
            return wake.IsPrivate ? loc.T("Asked for in a conversation with another person, so its text is not shown.") : wake.Note ?? "";
        }
    }
}

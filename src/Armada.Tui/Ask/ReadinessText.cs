namespace Armada.Tui.Ask
{
    using System;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// What a person reads before sending when nobody can answer, or not yet. The words are those of the dashboard's
    /// lib/turnReadiness.ts.
    /// </summary>
    internal static class ReadinessText
    {
        internal static string Of(LocalizationService loc, TurnReadiness readiness, string name)
        {
            string captain = readiness.CaptainName ?? loc.T("Captain");
            string people = readiness.People.Count > 0 ? String.Join(", ", readiness.People) : loc.T("An administrator");
            switch (readiness.State)
            {
                case TurnReadinessEnum.NoCaptain:
                    return readiness.CanChange
                        ? loc.T("{{name}} cannot answer you: it has no captain (AI agent) to work with. A message waits until you add one.", LocalizationArgs.Of("name", name))
                        : loc.T("{{name}} cannot answer you: no captain (AI agent) may work for you here. A message waits until this changes. Ask: {{people}}.", LocalizationArgs.Of("name", name, "people", people));
                case TurnReadinessEnum.SignedOut:
                    return readiness.CanChange
                        ? loc.T("{{name}} cannot answer you: the login of {{captain}} is signed out or turned off. A message waits until you sign it in.", LocalizationArgs.Of("name", name, "captain", captain))
                        : loc.T("{{name}} cannot answer you: the login of {{captain}} is signed out or turned off. A message waits until this changes. Ask: {{people}}.", LocalizationArgs.Of("name", name, "captain", captain, "people", people));
                case TurnReadinessEnum.Paused:
                    return readiness.UntilUtc.HasValue
                        ? loc.T("{{captain}} is paused until {{time}}. A message is answered after that.", LocalizationArgs.Of("captain", captain, "time", loc.FormatDateTime(readiness.UntilUtc.Value)))
                        : loc.T("{{captain}} is paused. A message is answered when it goes on.", LocalizationArgs.Of("captain", captain));
                case TurnReadinessEnum.Busy:
                    return loc.T("Every captain that can answer is busy.  Messages will be held until a captain is available.");
                default:
                    return "";
            }
        }
    }
}

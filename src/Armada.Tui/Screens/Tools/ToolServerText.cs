namespace Armada.Tui.Screens.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The words for tool servers: what one may do, how it answers, and what giving it to an employee means. English catalog
    /// keys unless a localizer is passed.
    /// </summary>
    public static class ToolServerText
    {
        #region Public-Methods

        /// <summary>
        /// What the tools of a server can do, in a few words.
        /// </summary>
        /// <param name="effect">Effect class.</param>
        /// <returns>English text.</returns>
        public static string Effect(ToolServerEffectClassEnum effect)
        {
            switch (effect)
            {
                case ToolServerEffectClassEnum.Writes: return "Writes";
                case ToolServerEffectClassEnum.Outward: return "Reaches outside";
                default: return "Only reads";
            }
        }

        /// <summary>
        /// What the tools of a server can do, as a sentence.
        /// </summary>
        /// <param name="effect">Effect class.</param>
        /// <returns>English text.</returns>
        public static string EffectMeaning(ToolServerEffectClassEnum effect)
        {
            switch (effect)
            {
                case ToolServerEffectClassEnum.Writes: return "Its tools change files, records or settings.";
                case ToolServerEffectClassEnum.Outward: return "Its tools reach people or systems outside, for example by sending a message.";
                default: return "Its tools look things up and change nothing.";
            }
        }

        /// <summary>
        /// How a server answered its last check.
        /// </summary>
        /// <param name="health">Health.</param>
        /// <returns>English text.</returns>
        public static string Health(ToolServerHealthEnum health)
        {
            switch (health)
            {
                case ToolServerHealthEnum.Healthy: return "Works";
                case ToolServerHealthEnum.Unhealthy: return "Does not work";
                case ToolServerHealthEnum.NotProbed: return "Cannot be tested from here";
                default: return "Never tested";
            }
        }

        /// <summary>
        /// How serious the health of a server is.
        /// </summary>
        /// <param name="health">Health.</param>
        /// <returns>Severity.</returns>
        public static StatusSeverityEnum Severity(ToolServerHealthEnum health)
        {
            if (health == ToolServerHealthEnum.Healthy) return StatusSeverityEnum.Success;
            return health == ToolServerHealthEnum.Unhealthy ? StatusSeverityEnum.Error : StatusSeverityEnum.Info;
        }

        /// <summary>
        /// The command or address of a server.
        /// </summary>
        /// <param name="server">Server.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="server"/> is null.</exception>
        public static string Target(ToolServer server)
        {
            ArgumentNullException.ThrowIfNull(server);
            return Target(server.Transport, server.Command, server.Arguments, server.Url);
        }

        /// <summary>
        /// The command or address a server has.
        /// </summary>
        /// <param name="transport">Transport.</param>
        /// <param name="command">Command.</param>
        /// <param name="arguments">Arguments.</param>
        /// <param name="url">Address.</param>
        /// <returns>Text.</returns>
        public static string Target(ToolServerTransportEnum transport, string? command, IEnumerable<string>? arguments, string? url)
        {
            return transport == ToolServerTransportEnum.Http ? url ?? "" : String.Join(" ", new[] { command ?? "" }.Concat(arguments ?? Array.Empty<string>()));
        }

        /// <summary>
        /// Whether a server needs a secret, which this release hands to a check and not to a run.
        /// </summary>
        /// <param name="server">Server.</param>
        /// <returns>True when it names a secret.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="server"/> is null.</exception>
        public static bool NeedsSecret(ToolServer server)
        {
            ArgumentNullException.ThrowIfNull(server);
            return server.Environment.Count + server.Headers.Count > 0;
        }

        /// <summary>
        /// Why the runs of an employee that has a server do not get it, or an empty list.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="server">Server.</param>
        /// <returns>Translated sentences.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<string> LeftOut(LocalizationService loc, ToolServer server)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(server);
            List<string> lines = new List<string>();
            if (NeedsSecret(server)) lines.Add(loc.T("It needs a secret. This release uses the secret for a check only, so no run gets this server yet."));
            if (!server.Hosts.Contains(ToolServer.AdmiralHost)) lines.Add(loc.T("It does not run on the Admiral, and runs on a Harbor do not get tool servers yet."));
            return lines;
        }

        /// <summary>
        /// What giving a server to an employee means, for the question before it.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="server">Server.</param>
        /// <param name="employee">Name of the employee.</param>
        /// <returns>Translated lines.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<string> Grant(LocalizationService loc, ToolServer server, string employee)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(server);
            List<string> lines = new List<string>
            {
                loc.T("{{employee}} can use {{server}} from its next run on.", LocalizationArgs.Of("employee", employee, "server", server.Name)),
                loc.T(EffectMeaning(server.EffectClass))
            };
            if (server.EffectClass != ToolServerEffectClassEnum.ReadOnly)
            {
                lines.Add(loc.T("Armada does not see the calls, so it cannot ask you before one. Give it only to an employee you would let do this alone."));
                lines.Add(loc.T("Shadow runs of {{employee}} are refused this server, because a shadow run may only read. They go on without it.", LocalizationArgs.Of("employee", employee)));
            }

            lines.AddRange(LeftOut(loc, server));
            if (server.Health == ToolServerHealthEnum.Unhealthy) lines.Add(loc.T("It did not answer when it was checked last."));
            return lines;
        }

        /// <summary>
        /// Where a server may run.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="hosts">Hosts.</param>
        /// <param name="harbors">Names of the Harbors by id.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Hosts(LocalizationService loc, IEnumerable<string> hosts, IReadOnlyDictionary<string, string> harbors)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(hosts);
            ArgumentNullException.ThrowIfNull(harbors);
            return String.Join(", ", hosts.Select(h => h == ToolServer.AdmiralHost ? loc.T("The Admiral") : harbors.TryGetValue(h, out string? name) ? name : h));
        }

        /// <summary>
        /// Secrets of the vault written as <c>NAME=secret</c>, one on a line.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <param name="secrets">What was read.</param>
        /// <returns>False when a line has no name or no secret.</returns>
        public static bool TrySecrets(string? text, out List<ToolServerSecretReference> secrets)
        {
            secrets = new List<ToolServerSecretReference>();
            foreach (string line in (text ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                int at = line.IndexOf('=');
                if (at < 1 || at == line.Length - 1) return false;
                secrets.Add(new ToolServerSecretReference { Name = line.Substring(0, at).Trim(), Secret = line.Substring(at + 1).Trim() });
            }

            return true;
        }

        #endregion
    }
}

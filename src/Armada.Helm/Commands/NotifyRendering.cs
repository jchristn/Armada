namespace Armada.Helm.Commands
{
    using System;
    using System.Linq;
    using Spectre.Console;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Builds the request of <c>armada notify add</c> and <c>update</c> and writes what they return.
    /// </summary>
    public static class NotifyRendering
    {
        /// <summary>
        /// The request for the options given.
        /// </summary>
        /// <param name="settings">Options.</param>
        /// <returns>The request.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the severity is unknown.</exception>
        public static NotificationEndpointRequest Request(NotifyWriteSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            NotificationEndpointRequest request = new NotificationEndpointRequest
            {
                Events = settings.Events == null || settings.Events.Length == 0 ? null : settings.Events.ToList(),
                CooldownSeconds = settings.Cooldown,
                CredentialSecret = settings.Credential
            };
            if (!String.IsNullOrWhiteSpace(settings.MinSeverity))
            {
                if (!Enum.TryParse(settings.MinSeverity.Trim(), true, out NotificationEventSeverityEnum severity)) throw new ArgumentException("Unknown severity " + settings.MinSeverity + " (Info, Warning or Critical)");
                request.MinSeverity = severity;
            }

            return request;
        }

        /// <summary>
        /// Write an endpoint and, once, its signing secret.
        /// </summary>
        /// <param name="result">What the server returned.</param>
        /// <param name="verb">What happened.</param>
        public static void Write(NotificationEndpointWriteResult? result, string verb)
        {
            if (result == null) return;
            AnsiConsole.MarkupLine("[green]" + Markup.Escape(verb) + "[/] " + Markup.Escape(result.Endpoint.Name + " (" + result.Endpoint.Id + ")"));
            if (result.SigningSecret != null)
            {
                AnsiConsole.MarkupLine("Signing secret, shown once: " + Markup.Escape(result.SigningSecret));
                AnsiConsole.MarkupLine("Each request carries X-Armada-Signature: t=<unix seconds>,v1=<hex HMAC-SHA256 of \"<t>.<body>\">.");
            }
        }
    }
}

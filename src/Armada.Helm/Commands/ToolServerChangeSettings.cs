namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// The fields of a tool server that armada toolserver add and update take.
    /// </summary>
    public abstract class ToolServerChangeSettings : OutputSettings
    {
        /// <summary>
        /// What the server is for
        /// </summary>
        [Description("What the server is for")]
        [CommandOption("--description <TEXT>")]
        public string? Description { get; set; } = null;

        /// <summary>
        /// Command of a stdio server, without arguments
        /// </summary>
        [Description("Command of a stdio server, without arguments")]
        [CommandOption("--command <COMMAND>")]
        public string? Command { get; set; } = null;

        /// <summary>
        /// An argument of the command; repeat for more
        /// </summary>
        [Description("An argument of the command; repeat for more")]
        [CommandOption("--arg <ARGUMENT>")]
        public string[]? Arguments { get; set; } = null;

        /// <summary>
        /// Address of a streamable HTTP server
        /// </summary>
        [Description("Address of a streamable HTTP server")]
        [CommandOption("--url <URL>")]
        public string? Url { get; set; } = null;

        /// <summary>
        /// An environment variable from a vault secret, as NAME=SECRET; repeat for more
        /// </summary>
        [Description("An environment variable from a vault secret, as NAME=SECRET; repeat for more")]
        [CommandOption("--env <NAME=SECRET>")]
        public string[]? Environment { get; set; } = null;

        /// <summary>
        /// A header from a vault secret, as NAME=SECRET; repeat for more
        /// </summary>
        [Description("A header from a vault secret, as NAME=SECRET; repeat for more")]
        [CommandOption("--header <NAME=SECRET>")]
        public string[]? Headers { get; set; } = null;

        /// <summary>
        /// A tool runs may use; repeat for more. None allows every tool
        /// </summary>
        [Description("A tool runs may use; repeat for more. None allows every tool")]
        [CommandOption("--tool <TOOL>")]
        public string[]? Tools { get; set; } = null;

        /// <summary>
        /// Where it may run: admiral or a Harbor id; repeat for more
        /// </summary>
        [Description("Where it may run: admiral or a Harbor id; repeat for more")]
        [CommandOption("--host <HOST>")]
        public string[]? Hosts { get; set; } = null;

        /// <summary>
        /// What its tools can do: ReadOnly, Writes or Outward
        /// </summary>
        [Description("What its tools can do: ReadOnly, Writes or Outward")]
        [CommandOption("--effect <CLASS>")]
        public ToolServerEffectClassEnum? Effect { get; set; } = null;

        /// <summary>
        /// Reject a reference that is not NAME=SECRET, and a server that is both a command and an address.
        /// </summary>
        /// <returns>The validation result.</returns>
        public override ValidationResult Validate()
        {
            foreach (string value in (Environment ?? Array.Empty<string>()).Concat(Headers ?? Array.Empty<string>()))
            {
                int at = value.IndexOf('=');
                if (at < 1 || at == value.Length - 1) return ValidationResult.Error("--env and --header take NAME=SECRET, where SECRET is the name or id of a vault secret (armada secret list), not its value.");
            }

            if (Command != null && Url != null) return ValidationResult.Error("Use --command for a stdio server or --url for an HTTP server, not both.");
            return base.Validate();
        }

        /// <summary>
        /// The request these settings describe. The transport follows from --url or --command.
        /// </summary>
        /// <param name="name">Name, or null to keep it.</param>
        /// <returns>The request.</returns>
        public ToolServerRequest ToRequest(string? name)
        {
            return new ToolServerRequest
            {
                Name = name,
                Description = Description,
                Transport = Url != null ? ToolServerTransportEnum.Http : Command != null ? ToolServerTransportEnum.Stdio : null,
                Command = Command,
                Arguments = Arguments?.ToList(),
                Url = Url,
                Environment = References(Environment),
                Headers = References(Headers),
                AllowedTools = Tools?.ToList(),
                Hosts = Hosts?.ToList(),
                EffectClass = Effect
            };
        }

        private static List<ToolServerSecretReference>? References(string[]? values)
        {
            return values?.Select(value => new ToolServerSecretReference { Name = value.Substring(0, value.IndexOf('=')), Secret = value.Substring(value.IndexOf('=') + 1) }).ToList();
        }
    }
}

namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for granting a secret.
    /// </summary>
    public class SecretGrantSettings : OutputSettings
    {
        /// <summary>
        /// Secret name or id (sec_ prefix)
        /// </summary>
        [Description("Secret name or id (sec_ prefix)")]
        [CommandArgument(0, "<SECRET>")]
        public string Secret { get; set; } = "";

        /// <summary>
        /// Employee that receives it, by name or id
        /// </summary>
        [Description("Employee that receives it, by name or id (emp_ prefix)")]
        [CommandOption("--employee")]
        public string? Employee { get; set; }

        /// <summary>
        /// Tool server of that employee that receives it instead
        /// </summary>
        [Description("Tool server of that employee that receives it instead, by name or id")]
        [CommandOption("--tool-server")]
        public string? ToolServer { get; set; }

        /// <summary>
        /// Workflow profile whose checks receive it when a person starts them
        /// </summary>
        [Description("Workflow profile (wfp_ prefix) whose checks receive it when a person starts them")]
        [CommandOption("--workflow-profile")]
        public string? WorkflowProfile { get; set; }

        /// <summary>
        /// Vessel it may be used on
        /// </summary>
        [Description("Vessel it may be used on, by name or id, or * for every vessel and for conversations (repeatable)")]
        [CommandOption("--vessel")]
        public string[] Vessels { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Registry it may publish to
        /// </summary>
        [Description("Registry it may publish to (repeatable; required for a registry key)")]
        [CommandOption("--registry")]
        public string[] Registries { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Duty it may be used for
        /// </summary>
        [Description("Duty it may be used for, such as Build (repeatable; default every duty)")]
        [CommandOption("--duty")]
        public string[] Duties { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Variable that holds the value, or the path of its file with --file
        /// </summary>
        [Description("Variable that holds the value, or the path of its file with --file (default: the name of the secret in capitals)")]
        [CommandOption("--variable")]
        public string? Variable { get; set; }

        /// <summary>
        /// Hand the value over as a file
        /// </summary>
        [Description("Hand the value over as an owner-only file that is removed when the run ends")]
        [CommandOption("--file")]
        public bool File { get; set; }

        /// <summary>
        /// Name of that file
        /// </summary>
        [Description("Name of that file")]
        [CommandOption("--file-name")]
        public string? FileName { get; set; }

        /// <summary>
        /// Keep the value with Armada, whose tools use it for the run
        /// </summary>
        [Description("Keep the value with Armada, whose tools use it for the run")]
        [CommandOption("--brokered")]
        public bool Brokered { get; set; }

        /// <summary>
        /// Harbor that a value the Admiral keeps may be sent to
        /// </summary>
        [Description("Harbor (hbr_ prefix) that a value the Admiral keeps may be sent to")]
        [CommandOption("--harbor")]
        public string? Harbor { get; set; }

        /// <summary>
        /// What the key can do at its registry, in your words
        /// </summary>
        [Description("What the key itself can do where it was issued, in your words")]
        [CommandOption("--key-reach")]
        public string? KeyReach { get; set; }

        /// <summary>
        /// Days until it ends
        /// </summary>
        [Description("Days until it ends (default: it does not)")]
        [CommandOption("--days")]
        public int? ExpiresDays { get; set; }

        /// <summary>
        /// Let a manager pass it down to employees below it
        /// </summary>
        [Description("Let the employee pass it down to employees below it")]
        [CommandOption("--delegable")]
        public bool Delegable { get; set; }

        /// <summary>
        /// Say what it would do and grant nothing
        /// </summary>
        [Description("Say what it would do and grant nothing")]
        [CommandOption("--preview")]
        public bool Preview { get; set; }
    }
}

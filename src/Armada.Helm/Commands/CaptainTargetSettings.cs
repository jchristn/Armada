namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Who runs the work: the captain target options shared by <c>armada go</c>, <c>mission create</c> and
    /// <c>voyage create</c>. With none of <c>--captain</c>, <c>--login</c> or <c>--runtime</c> no target is sent and
    /// routing is exactly as in 1.5.0.
    /// </summary>
    public class CaptainTargetSettings : OutputSettings
    {
        /// <summary>
        /// Run on this captain (ID or name).
        /// </summary>
        [Description("Run on this captain (ID or name); not strict unless --strict")]
        [CommandOption("--captain <CAPTAIN>")]
        public string? Captain { get; set; }

        /// <summary>
        /// Run on any captain bound to this runtime login (ID or name).
        /// </summary>
        [Description("Run on any captain bound to this runtime login (ID or name); strict unless --no-strict")]
        [CommandOption("--login <LOGIN>")]
        public string? Login { get; set; }

        /// <summary>
        /// Run on any captain of this runtime.
        /// </summary>
        [Description("Run on any captain of this runtime (claude, codex, gemini, agy, ...); strict unless --no-strict")]
        [CommandOption("--runtime <RUNTIME>")]
        public string? Runtime { get; set; }

        /// <summary>
        /// Optional model, with --runtime.
        /// </summary>
        [Description("With --runtime: only captains that use this model")]
        [CommandOption("--model <MODEL>")]
        public string? Model { get; set; }

        /// <summary>
        /// Selection strategy among the matching captains.
        /// </summary>
        [Description("How to pick among matching captains: lowest-usage, first-available, drain or fastest (default: the employee, then the server setting)")]
        [CommandOption("--strategy <STRATEGY>")]
        public string? Strategy { get; set; }

        /// <summary>
        /// Wait for a matching captain instead of falling back to other captains.
        /// </summary>
        [Description("Wait for a matching captain instead of falling back (default for --login and --runtime)")]
        [CommandOption("--strict")]
        public bool Strict { get; set; } = false;

        /// <summary>
        /// Fall back to other captains when no matching captain is free.
        /// </summary>
        [Description("Fall back to other captains when no matching captain is free (default for --captain)")]
        [CommandOption("--no-strict")]
        public bool NoStrict { get; set; } = false;
    }
}

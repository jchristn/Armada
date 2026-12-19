namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the employee memory commands.
    /// </summary>
    public class EmployeeMemorySettings : EmployeeRecordsSettings
    {
        /// <summary>
        /// The note to show, change, pin, unpin or remove.
        /// </summary>
        [Description("Note ID (mem_ prefix), for show, update, pin, unpin and remove")]
        [CommandArgument(1, "[memoryId]")]
        public string? MemoryId { get; set; }

        /// <summary>
        /// Employee (default), Team or Organization.
        /// </summary>
        [Description("Employee (default), Team (a manager's note for everyone below it) or Organization (the root's note for everyone)")]
        [CommandOption("--scope <SCOPE>")]
        public string? Scope { get; set; }

        /// <summary>
        /// Note text.
        /// </summary>
        [Description("Note text")]
        [CommandOption("--content <TEXT>")]
        public string? Content { get; set; }

        /// <summary>
        /// One-line summary.
        /// </summary>
        [Description("One-line summary")]
        [CommandOption("--summary <TEXT>")]
        public string? Summary { get; set; }

        /// <summary>
        /// Stable key; a note with the same key in the same scope is replaced.
        /// </summary>
        [Description("Stable key; a note with the same key in the same scope is replaced")]
        [CommandOption("--key <KEY>")]
        public string? Key { get; set; }

        /// <summary>
        /// Topic.
        /// </summary>
        [Description("Topic, for example code-style")]
        [CommandOption("--topic <TOPIC>")]
        public string? Topic { get; set; }

        /// <summary>
        /// Episodic, Semantic or Procedural.
        /// </summary>
        [Description("Episodic, Semantic (default) or Procedural")]
        [CommandOption("--type <TYPE>")]
        public string? Type { get; set; }

        /// <summary>
        /// Pin the note on add.
        /// </summary>
        [Description("Pin the note: every prompt of the employees that read it carries it")]
        [CommandOption("--pin")]
        public bool Pin { get; set; }

        /// <summary>
        /// Mark the note as from untrusted content.
        /// </summary>
        [Description("The note came from untrusted content (an issue, a pull request, a file, command output)")]
        [CommandOption("--untrusted")]
        public bool Untrusted { get; set; }

        /// <summary>
        /// List what the employee reads, not only its own notes.
        /// </summary>
        [Description("List also what the employee reads: the notes below it, its managers' team notes and its organization's notes")]
        [CommandOption("--reads")]
        public bool Reads { get; set; }

        /// <summary>
        /// List only pinned notes.
        /// </summary>
        [Description("List only pinned notes")]
        [CommandOption("--pinned")]
        public bool PinnedOnly { get; set; }

        /// <summary>
        /// The version read, for update; the version on the server when left out.
        /// </summary>
        [Description("For update: the version you read; refused if the note moved on. Default: the version stored now")]
        [CommandOption("--expected-version <N>")]
        public int? ExpectedVersion { get; set; }

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("For remove: do not ask (required without a terminal)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}

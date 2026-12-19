namespace Test.Shared.Infrastructure.Scenarios
{
    using System.Collections.Generic;
    using System.Text.Json.Nodes;

    /// <summary>
    /// One thing an employee does in a run: a tool call, a commit or a line of text.
    /// </summary>
    public sealed class ScenarioAct
    {
        /// <summary>
        /// Tool to call.
        /// </summary>
        public string? Call { get; set; } = null;

        /// <summary>
        /// Arguments. {{vessel:NAME}} and {{employee:NAME}} stand for ids, {{saved:KEY}} for an id an earlier call answered with, {{prompt:PREFIX_}} for the last id with that prefix in the prompt.
        /// </summary>
        public JsonNode? With { get; set; } = null;

        /// <summary>
        /// Keeps the first id with a prefix from the answer, under a key.
        /// </summary>
        public Dictionary<string, string> Save { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Text the answer holds. A call that is to be refused, or to wait for a person, names the words here.
        /// </summary>
        public string? Gets { get; set; } = null;

        /// <summary>
        /// Whether the answer of the call is an error or a proposal, as the limits of the employee ask.
        /// </summary>
        public bool Refused { get; set; } = false;

        /// <summary>
        /// Path of a file to write and commit.
        /// </summary>
        public string? Commit { get; set; } = null;

        /// <summary>
        /// Content of the file.
        /// </summary>
        public string Content { get; set; } = "Done.\n";

        /// <summary>
        /// Folder of the organization whose files are copied over the repository and committed in one go.
        /// </summary>
        public string? CommitFolder { get; set; } = null;

        /// <summary>
        /// Commit message of that folder.
        /// </summary>
        public string Message { get; set; } = "";

        /// <summary>
        /// Line to say.
        /// </summary>
        public string? Say { get; set; } = null;
    }
}

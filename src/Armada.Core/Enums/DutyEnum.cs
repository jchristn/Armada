namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an employee does in a stage. The duty, and never the employee's name, decides the output contract, the tool
    /// scope and the recovery behavior.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DutyEnum
    {
        /// <summary>
        /// A free-form result with no output contract.
        /// </summary>
        General,

        /// <summary>
        /// Breaks work into a typed plan.
        /// </summary>
        Plan,

        /// <summary>
        /// Writes requirements.
        /// </summary>
        Specify,

        /// <summary>
        /// Changes a repository.
        /// </summary>
        Build,

        /// <summary>
        /// Writes and runs tests.
        /// </summary>
        Test,

        /// <summary>
        /// Checks style.
        /// </summary>
        Lint,

        /// <summary>
        /// Reviews usability.
        /// </summary>
        ReviewUsability,

        /// <summary>
        /// Verifies the work of others and gives a verdict.
        /// </summary>
        Judge,

        /// <summary>
        /// Records memories.
        /// </summary>
        Record,

        /// <summary>
        /// Manages a team: assigns work, answers requests from below and decides. Runs as turns only.
        /// </summary>
        Manage,

        /// <summary>
        /// Talks with people in an office. Runs as turns only.
        /// </summary>
        Converse,

        /// <summary>
        /// Answers a question with a report: a summary, a body, sources with links and a stated confidence. Needs no
        /// repository (AG-6.13).
        /// </summary>
        Research,

        /// <summary>
        /// Sorts incoming items: a classification, a priority, duplicates found and where each goes. Works through tools,
        /// with no repository (AG-6.13).
        /// </summary>
        Triage,

        /// <summary>
        /// Prepares a release and publishes it (AG-8.10): proposes a version and notes, and pushes what another employee verified.
        /// </summary>
        Release,

        /// <summary>
        /// Runs operations: builds and pushes container images, deploys, looks after servers and environments, runs scripts,
        /// and changes the files these need. What it did cannot be taken back by running it again.
        /// </summary>
        Operate,

        /// <summary>
        /// Reviews code, configuration and dependencies for security defects and reports them. It fixes nothing, and its report
        /// never decides whether work lands.
        /// </summary>
        SecurityReview,

        /// <summary>
        /// Writes and updates documentation: README, guides, API documents and changelogs. It checks them against the code and
        /// changes no application code.
        /// </summary>
        Document
    }
}

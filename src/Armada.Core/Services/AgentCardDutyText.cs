namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// What an Agent Card says about a duty: a name, a sentence and an example request (AG-3.10). A duty with no line here
    /// gets a sentence made from its name, and the lint asks for an example.
    /// </summary>
    public static class AgentCardDutyText
    {
        #region Private-Members

        private static readonly Dictionary<string, string[]> _Text = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["General"] = new[] { "General work", "Does a task that no other duty covers and reports what it did.", "Look into why the nightly export is slow and write down what you find." },
            ["Plan"] = new[] { "Planning", "Breaks an objective into slices of work that can each be built, tested and reviewed on their own.", "Plan the work to add single sign-on to the admin pages." },
            ["Specify"] = new[] { "Specifying", "Writes what a change must do: the acceptance criteria, what is out of scope and how it rolls out.", "Write acceptance criteria for exporting invoices as CSV." },
            ["Build"] = new[] { "Building", "Changes code in a repository to do what a mission asks, and commits the result.", "Add a retry with backoff to the webhook sender." },
            ["Test"] = new[] { "Testing", "Writes and runs tests for a change and reports what passes and what fails.", "Add tests for the date parsing in the import module." },
            ["Lint"] = new[] { "Linting", "Runs the linters and formatters of a repository and fixes what they report.", "Fix the lint warnings in the API project." },
            ["ReviewUsability"] = new[] { "Usability review", "Reviews a change as a person using it would, and reports what is hard to understand or to do.", "Review the new onboarding screens for anything confusing." },
            ["Judge"] = new[] { "Judging", "Reviews a change against its mission and gives a verdict: pass, or what has to change.", "Review the change to the payment retry logic." },
            ["Record"] = new[] { "Recording", "Reads what happened in a voyage and records what was learned as memories.", "Record what we learned from the work merged this week." },
            ["Manage"] = new[] { "Managing", "Gives work to the employees below it, follows it and answers their requests.", "Get the reporting bugs fixed by the end of the week." },
            ["Converse"] = new[] { "Conversation", "Talks with people and other employees and turns what they ask for into work.", "What is the team working on today?" },
            ["Research"] = new[] { "Research", "Finds things out and writes a report with sources.", "Compare three job queue libraries for our stack." },
            ["Triage"] = new[] { "Triage", "Sorts incoming issues and incidents by urgency and says who should take each.", "Triage the bugs reported since Monday." },
            ["Release"] = new[] { "Releasing", "Prepares and ships a release: versions, notes, packages and the checks before it.", "Prepare the 2.1.0 release." },
            ["Operate"] = new[] { "Operations", "Builds and pushes container images, deploys, looks after servers and environments, and runs scripts.", "Build and push the 2.1.0 images with build-all.sh." },
            ["SecurityReview"] = new[] { "Security review", "Reviews code, configuration and dependencies for security defects and reports findings with the fixes it recommends. It fixes nothing itself.", "Review the sign-in endpoints for ways around authentication." },
            ["Document"] = new[] { "Documentation", "Writes and updates README files, guides, API documents and changelogs, and checks them against the code.", "Bring the install guide up to date with the current command line options." }
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// The name of the skill a duty gives.
        /// </summary>
        /// <param name="duty">Duty.</param>
        /// <returns>Name.</returns>
        public static string Name(DutyEnum duty)
        {
            return _Text.TryGetValue(duty.ToString(), out string[]? text) ? text[0] : duty.ToString();
        }

        /// <summary>
        /// What an employee does with a duty, in a sentence.
        /// </summary>
        /// <param name="duty">Duty.</param>
        /// <returns>Description.</returns>
        public static string Description(DutyEnum duty)
        {
            return _Text.TryGetValue(duty.ToString(), out string[]? text) ? text[1] : "Does the work of the " + duty + " duty.";
        }

        /// <summary>
        /// An example request for a duty, or null when there is none.
        /// </summary>
        /// <param name="duty">Duty.</param>
        /// <returns>Example, or null.</returns>
        public static string? Example(DutyEnum duty)
        {
            return _Text.TryGetValue(duty.ToString(), out string[]? text) ? text[2] : null;
        }

        #endregion
    }
}

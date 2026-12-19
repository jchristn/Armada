namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A conversation on a vessel lands nothing (AG-3.5): its turns run in a real checkout, and what they commit there reaches
    /// neither the remote, nor the person's own checkout, nor the merge queue.
    /// </summary>
    public sealed class ReadingDockE2ESuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ReadingDock";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Reading docks on the scripted captain (AG-3.5)", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "conversation_lands_nothing", "A turn that commits in the reading dock of a vessel that merges and pushes lands nothing, and archiving reclaims the dock",
                    LandsNothingAsync, tags: new[] { TestTags.Negative, TestTags.EndToEnd })
            });
        }

        private static async Task LandsNothingAsync(CancellationToken token)
        {
            using ScriptedAdmiral admiral = await ScriptedAdmiral.StartAsync("reading-dock").ConfigureAwait(false);
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admiral.Person, "reading", LandingModeEnum.MergeAndPush).ConfigureAwait(false);
            Captain captain = await LiveServerSetup.CreateCaptainAsync(admiral.Person, "reader").ConfigureAwait(false);
            admiral.Organization.Play(captain.Name, run => new ScriptedCaptainScript().CommitFile("notes/" + run.LaunchNumber + ".txt", "Written while reading.\n").Say("Read it " + run.LaunchNumber + " times."));
            string remoteBefore = Refs(setup.BarePath);
            string checkoutBefore = Refs(setup.WorkingDirectory);

            Conversation conversation = (await admiral.Person.Conversations.CreateAsync(new ConversationCreateRequest { Title = "How does it work?", CaptainId = captain.Id, VesselId = setup.Vessel.Id }).ConfigureAwait(false))!;
            await admiral.AskAsync(conversation.Id, "What does this repository do?", "Read it 1 times.").ConfigureAwait(false);
            await admiral.AskAsync(conversation.Id, "And now?", "Read it 2 times.").ConfigureAwait(false);
            AssertTrue(admiral.Organization.Errors.IsEmpty, "scripts ran without errors: " + String.Join("; ", admiral.Organization.Errors));

            List<ScriptedCaptainRun> runs = admiral.Organization.RunsOf(captain.Name);
            string dock = runs[0].WorkingDirectory;
            AssertEqual(dock, runs[1].WorkingDirectory, "both turns read in one dock");
            AssertFalse(String.Equals(Path.GetFullPath(dock), Path.GetFullPath(setup.WorkingDirectory), StringComparison.Ordinal), "never in the person's own checkout");
            AssertEqual(0, LiveServerSetup.Git(dock, out string log, "log", "--oneline", "-n", "5"), log);
            AssertContains("Add notes/1.txt", log, "the turn did commit in the dock");

            DatabaseDriver db = admiral.Server.Server!.Components.Database;
            AssertEqual(0, (await db.Missions.EnumerateAsync(token).ConfigureAwait(false)).Count, "no mission");
            AssertEqual(0, (await db.MergeEntries.EnumerateAsync(token).ConfigureAwait(false)).Count, "nothing queued to land");
            AssertEqual(remoteBefore, Refs(setup.BarePath), "the remote is as it was");
            AssertEqual(checkoutBefore, Refs(setup.WorkingDirectory), "the person's checkout is as it was");

            await admiral.Person.Conversations.UpdateAsync(conversation.Id, new ConversationUpdateRequest { Archived = true }).ConfigureAwait(false);
            AssertNull((await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false))!.DockId, "archiving forgets the dock");
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(!Directory.Exists(dock)), 30000).ConfigureAwait(false), "and removes the checkout");
            AssertEqual(remoteBefore, Refs(setup.BarePath), "still nothing landed");
        }

        // Every branch and what it points at.
        private static string Refs(string repository)
        {
            int exit = LiveServerSetup.Git(repository, out string refs, "for-each-ref", "--format=%(refname) %(objectname)");
            AssertEqual(0, exit, refs);
            return refs;
        }
    }
}

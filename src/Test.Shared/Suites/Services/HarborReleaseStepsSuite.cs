namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Releases;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Harbor's side of a release (AG-8.22): its record of pushes, and what a step may touch.
    /// </summary>
    public sealed class HarborReleaseStepsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.HarborReleaseSteps";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Release steps on a Harbor", new List<TestCaseDescriptor>
            {
                Case("ledger_once", "A push id begins once, also after the Harbor started again", TestTags.Positive, Once),
                Case("ledger_unreadable", "A record of pushes that cannot be read or written lets nothing begin", TestTags.Negative, Unreadable),
                Case("ledger_parallel", "One of many that begin the same push at once gets it", TestTags.Reliability, ParallelAsync),
                Case("confined", "A step reads, writes and runs inside the release folder only", TestTags.Negative, ConfinedAsync),
                Case("push_lease_end_fails", "A push that ran answers as a push when ending its key's lease then fails, so it is not pushed again (O-31)", TestTags.Negative, LeaseEndFailsAsync),
                Case("push_refused", "A push of a changed file, with an unreadable key, into a folder or under a used id never begins", TestTags.Negative, PushRefusedAsync),
                Case("short_key_given_back", "A key too short to keep out of an answer is not used, and what was resolved is given back", TestTags.Negative, ShortKeyAsync)
            });
        }

        private static Task Once(CancellationToken ct)
        {
            string path = Path.Combine(TestTemp.NewDirectory("pushes"), "pushes.json");
            SettableTimeProvider clock = new SettableTimeProvider();
            HarborPushLedger first = new HarborPushLedger(path, clock);
            AssertNull(first.TryBegin("a", TimeSpan.FromMinutes(5)));
            AssertEqual(HarborPushStateEnum.Running, first.TryBegin("a", TimeSpan.FromMinutes(5))!.State);
            AssertNull(first.TryBegin("b", TimeSpan.Zero));
            first.Part("b", "one");
            AssertEqual(HarborPushStateEnum.Succeeded, first.End("b", true).State);
            AssertEqual(HarborPushStateEnum.Closed, first.Close("c").State);

            HarborPushLedger again = new HarborPushLedger(path, clock);
            AssertEqual(HarborPushStateEnum.Running, again.Close("a").State, "its command may still run");
            clock.Advance(TimeSpan.FromMinutes(5));
            AssertEqual(HarborPushStateEnum.Unknown, again.Close("a").State, "and nobody saw it end");
            AssertEqual(HarborPushStateEnum.Running, first.Close("a").State, "where it runs, the deadline says nothing");
            AssertEqual(HarborPushStateEnum.Unknown, again.TryBegin("a", TimeSpan.Zero)!.State);
            AssertEqual("Succeeded one", again.TryBegin("b", TimeSpan.Zero)!.State + " " + again.Close("b").Parts.Single());
            AssertEqual(HarborPushStateEnum.Closed, again.TryBegin("c", TimeSpan.Zero)!.State, "a closed push never begins");
            return Task.CompletedTask;
        }

        private static Task Unreadable(CancellationToken ct)
        {
            string directory = TestTemp.NewDirectory("pushes");
            foreach (string content in new[] { "", "{", "null", "[{\"PushId\":\"a\"},{\"PushId\":\"a\"}]" })
            {
                string path = Path.Combine(directory, Guid.NewGuid().ToString("N"));
                File.WriteAllText(path, content);
                HarborPushLedger ledger = new HarborPushLedger(path);
                AssertThrows<InvalidOperationException>(() => ledger.TryBegin("x", TimeSpan.Zero), "'" + content + "'");
                AssertThrows<InvalidOperationException>(() => ledger.Close("x"), "'" + content + "'");
                AssertEqual(content, File.ReadAllText(path), "it is left for a person");
            }

            string file = Path.Combine(directory, "file");
            File.WriteAllText(file, "");
            HarborPushLedger nowhere = new HarborPushLedger(Path.Combine(file, "pushes.json"));
            for (int i = 0; i < 2; i++) AssertThrows<InvalidOperationException>(() => nowhere.TryBegin("x", TimeSpan.Zero), "not written, not begun");
            return Task.CompletedTask;
        }

        private static async Task ParallelAsync(CancellationToken ct)
        {
            HarborPushLedger ledger = new HarborPushLedger(Path.Combine(TestTemp.NewDirectory("pushes"), "pushes.json"));
            HarborPushRecord?[] answers = await Task.WhenAll(Enumerable.Range(0, 24).Select(i => Task.Run(() => ledger.TryBegin("a", TimeSpan.Zero), ct))).ConfigureAwait(false);
            AssertEqual(1, answers.Count(a => a == null));
        }

        private static async Task ConfinedAsync(CancellationToken ct)
        {
            string root = TestTemp.NewDirectory("steps");
            using HarborReleaseHandler handler = Handler(root);
            string made = (await handler.HandleAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.CreateDirectory, ReleaseId = "rel_../../x", Folder = "../build" }, ct).ConfigureAwait(false)).Path!;
            string docks = Path.Combine(root, "docks");
            AssertEqual(Path.GetFullPath(made), made);
            AssertEqual(Path.Combine(docks, "_releases"), Path.GetDirectoryName(Path.GetDirectoryName(made)));
            foreach (string name in new[] { "..", ".", "" })
            {
                string? other = (await handler.HandleAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.CreateDirectory, ReleaseId = name, Folder = name }, ct).ConfigureAwait(false)).Path;
                AssertTrue(other == null || Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(other))) == Path.Combine(docks, "_releases"), "'" + name + "' gives " + other);
            }

            string secret = Path.Combine(root, "secret.txt");
            File.WriteAllText(secret, "private");
            Directory.CreateDirectory(Path.Combine(docks, "vessel"));
            File.CreateSymbolicLink(Path.Combine(made, "link.txt"), secret);

            foreach (string directory in new[] { "", "relative", root, docks, Path.Combine(docks, "vessel"), Path.GetDirectoryName(made)! + "/../..", made + "/../../../vessel" })
                foreach (HarborReleaseOperationEnum operation in new[] { HarborReleaseOperationEnum.List, HarborReleaseOperationEnum.Read, HarborReleaseOperationEnum.Write, HarborReleaseOperationEnum.Run, HarborReleaseOperationEnum.RemoveDirectory, HarborReleaseOperationEnum.Push })
                    AssertNotNull((await handler.HandleAsync(new HarborReleaseRequest { Operation = operation, Directory = directory, FileName = "a", Data = new byte[] { 1 }, Command = "echo 1", TimeoutMs = 5000, PushId = "p", Registry = new PackageRegistry { Kind = RegistryKindEnum.Npm, Url = "http://127.0.0.1:1" } }, ct).ConfigureAwait(false)).Error, operation + " in '" + directory + "'");
            foreach (string file in new[] { "", "../x", secret, "link.txt", ".git/config" })
                foreach (HarborReleaseOperationEnum operation in new[] { HarborReleaseOperationEnum.Read, HarborReleaseOperationEnum.Write })
                {
                    HarborReleaseResult result = await handler.HandleAsync(new HarborReleaseRequest { Operation = operation, Directory = made, FileName = file, Data = new byte[] { 1 } }, ct).ConfigureAwait(false);
                    AssertTrue(result.Data == null && (result.Error != null || operation == HarborReleaseOperationEnum.Read), operation + " of '" + file + "'");
                }

            AssertEqual("private", File.ReadAllText(secret));
            AssertTrue(Directory.Exists(Path.Combine(docks, "vessel")));
            AssertNull((await handler.HandleAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.Write, Directory = made, FileName = "a.txt", Data = new byte[] { 65 } }, ct).ConfigureAwait(false)).Error);
            AssertEqual(1, (await handler.HandleAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.Read, Directory = made, FileName = "a.txt" }, ct).ConfigureAwait(false)).Data!.Length);
            AssertNotNull((await handler.HandleAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.Write, Directory = made, FileName = "a.txt", Offset = 9, Data = new byte[] { 65 } }, ct).ConfigureAwait(false)).Error, "a part that is missing");
        }

        private static async Task PushRefusedAsync(CancellationToken ct)
        {
            string root = TestTemp.NewDirectory("steps");
            string pushes = Path.Combine(root, "pushes.json");
            using HarborReleaseHandler handler = Handler(root);
            string made = (await handler.HandleAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.CreateDirectory, ReleaseId = "rel_a", Folder = "push" }, ct).ConfigureAwait(false)).Path!;
            File.WriteAllText(Path.Combine(made, "a.tgz"), "package");
            string ran = Path.Combine(root, "ran");
            HarborReleaseRequest Request(string url, string script, string digest, SecretReference? key = null)
            {
                return new HarborReleaseRequest
                {
                    Operation = HarborReleaseOperationEnum.Push, ReleaseId = "rel_a", Directory = made, PushId = "p", TimeoutMs = 10000, Secret = key, Registry = new PackageRegistry { Name = "r", Kind = RegistryKindEnum.Npm, Url = url },
                    Steps = new List<PublishStep> { new PublishStep { FileName = "a.tgz", Script = script, Sha256 = digest, Command = "touch '" + ran + "'" } }
                };
            }

            string good = ReleaseArtifactDigests.Sha256(File.ReadAllBytes(Path.Combine(made, "a.tgz")));
            string script = OperatingSystem.IsWindows() ? "publish-1.cmd" : "publish-1.sh";
            AssertNotNull((await handler.HandleAsync(Request("http://127.0.0.1:1", script, new string('0', 64)), ct).ConfigureAwait(false)).Error, "a changed file");
            AssertNotNull((await handler.HandleAsync(Request(root, script, good), ct).ConfigureAwait(false)).Error, "a folder");
            AssertNotNull((await handler.HandleAsync(Request("http://127.0.0.1:1", "../run.sh", good), ct).ConfigureAwait(false)).Error, "a script elsewhere");
            HarborReleaseResult keyless = await handler.HandleAsync(Request("http://127.0.0.1:1", script, good, new SecretReference { SecretId = "sec_none", HarborId = "hbr_steps" }), ct).ConfigureAwait(false);
            AssertTrue(keyless.KeyProblem && keyless.Error != null);
            AssertFalse(File.Exists(pushes) || File.Exists(ran), "nothing began");

            await handler.HandleAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.Settle, PushIds = new List<string> { "p" } }, ct).ConfigureAwait(false);
            HarborReleaseResult late = await handler.HandleAsync(Request("http://127.0.0.1:1", script, good), ct).ConfigureAwait(false);
            AssertEqual(HarborPushStateEnum.Closed, late.Pushes.Single().State, "a request that arrives after the push was given up");
            AssertTrue(late.Outputs.Count == 0 && !File.Exists(ran));
        }

        private static async Task LeaseEndFailsAsync(CancellationToken ct)
        {
            string root = TestTemp.NewDirectory("steps");
            LeaseEndFailingSecretProvider secrets = new LeaseEndFailingSecretProvider();
            using HarborReleaseHandler handler = Handler(root, secrets);
            string made = (await handler.HandleAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.CreateDirectory, ReleaseId = "rel_a", Folder = "push" }, ct).ConfigureAwait(false)).Path!;
            File.WriteAllText(Path.Combine(made, "a.tgz"), "package");
            string ran = Path.Combine(root, "ran");
            string script = OperatingSystem.IsWindows() ? "publish-1.cmd" : "publish-1.sh";
            HarborReleaseRequest request = new HarborReleaseRequest
            {
                Operation = HarborReleaseOperationEnum.Push, ReleaseId = "rel_a", Directory = made, PushId = "p_lease", TimeoutMs = 10000, Secret = new SecretReference { SecretId = "sec_key", HarborId = "hbr_steps" },
                Registry = new PackageRegistry { Name = "r", Kind = RegistryKindEnum.Npm, Url = "http://127.0.0.1:1" },
                Steps = new List<PublishStep> { new PublishStep { FileName = "a.tgz", Script = script, Sha256 = ReleaseArtifactDigests.Sha256(File.ReadAllBytes(Path.Combine(made, "a.tgz"))), Command = "publish", Content = OperatingSystem.IsWindows() ? "@echo off\r\ntype nul > \"" + ran + "\"\r\n" : "#!/bin/sh\ntouch '" + ran + "'\n" } }
            };

            HarborReleaseResult pushed = await handler.HandleAsync(request, ct).ConfigureAwait(false);
            string seen = (pushed.Error ?? "no error") + " | " + String.Join(" | ", pushed.Outputs.Select(o => o.ExitCode + " " + o.StandardOutput + " " + o.StandardError)) + " | pushes " + pushed.Pushes.Count;
            AssertEqual(1, secrets.Releases, "the lease end was asked for: " + seen);
            AssertNull(pushed.Error, "the answer is the push's, not the failed lease end: " + seen);
            AssertTrue(File.Exists(ran), "the push ran: " + String.Join(" | ", pushed.Outputs.Select(o => o.ExitCode + " " + o.StandardOutput + " " + o.StandardError)));
            AssertEqual(1, pushed.Pushes.Count, seen);
            AssertEqual(HarborPushStateEnum.Succeeded, pushed.Pushes[0].State);
            File.Delete(ran);
            AssertEqual(made, (await handler.HandleAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.CreateDirectory, ReleaseId = "rel_a", Folder = "push" }, ct).ConfigureAwait(false)).Path);
            File.WriteAllText(Path.Combine(made, "a.tgz"), "package");
            HarborReleaseResult again = await handler.HandleAsync(request, ct).ConfigureAwait(false);
            AssertEqual(1, again.Pushes.Count, "the same push asked again: " + (again.Error ?? "no error"));
            AssertEqual(HarborPushStateEnum.Succeeded, again.Pushes[0].State, "the same push asked again is answered from the ledger");
            AssertFalse(File.Exists(ran), "and does not run again");
        }

        private static HarborReleaseHandler Handler(string root, ISecretProvider secrets)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            HarborDockSettings docks = new HarborDockSettings { DocksDirectory = Path.Combine(root, "docks"), ReposDirectory = Path.Combine(root, "repos") };
            return new HarborReleaseHandler(secrets, new ArmadaSettings(), new HarborDockManager(() => docks, logging), new HarborPushLedger(Path.Combine(root, "pushes.json")));
        }

        private static async Task ShortKeyAsync(CancellationToken ct)
        {
            string root = TestTemp.NewDirectory("short-key");
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            CountingSecretProvider secrets = new CountingSecretProvider("abc");
            HarborDockSettings docks = new HarborDockSettings { DocksDirectory = Path.Combine(root, "docks"), ReposDirectory = Path.Combine(root, "repos") };
            using HarborReleaseHandler handler = new HarborReleaseHandler(secrets, new ArmadaSettings(), new HarborDockManager(() => docks, logging), new HarborPushLedger(Path.Combine(root, "pushes.json")));
            HarborReleaseResult result = await handler.HandleAsync(new HarborReleaseRequest
            {
                RequestId = "short", Operation = HarborReleaseOperationEnum.DeleteTag, TenantId = "ten_short", Package = "widgets", Version = "1.0.0",
                Registry = new PackageRegistry { Id = "reg_short", Kind = RegistryKindEnum.Oci, Url = "http://127.0.0.1:1" }, Secret = new SecretReference { SecretId = "sec_short", HarborId = "hbr_steps" }
            }, ct).ConfigureAwait(false);
            AssertTrue(result.KeyProblem && result.Error != null, "the short key is refused: " + result.Error);
            AssertEqual(1, secrets.Released, "the resolution is given back, so a lease ends");
        }

        private static HarborReleaseHandler Handler(string root)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            HostSecretStore store = new HostSecretStore(Path.Combine(root, "held"), new SecretProtector(new MasterKeyProvider(new MemoryCredentialStore(), "held", Path.Combine(root, "held.key"))));
            SecretProviderSet secrets = HeldSecretProvider.ForHarbor("hbr_steps", store, new[] { root }, (tenant, request, token) => throw new InvalidOperationException());
            HarborDockSettings docks = new HarborDockSettings { DocksDirectory = Path.Combine(root, "docks"), ReposDirectory = Path.Combine(root, "repos") };
            return new HarborReleaseHandler(secrets, new ArmadaSettings(), new HarborDockManager(() => docks, logging), new HarborPushLedger(Path.Combine(root, "pushes.json")));
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}

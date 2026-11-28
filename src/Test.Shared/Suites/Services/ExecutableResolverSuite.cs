namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <see cref="CliExecutableResolver"/> (ML-2.15): Windows extension order, npm .cmd shims resolved to node plus their
    /// JavaScript entry (or the .exe they wrap), other batch files on PATH refused, explicit paths launched as given, and
    /// the Unix execute bit. The Windows rules are exercised on every host by turning them on explicitly, with shims that
    /// match what npm writes for claude, codex and gemini.
    /// </summary>
    public sealed class ExecutableResolverSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("shim_target_parsed", "The npm shim's real target is read past the node.exe probe", TestTags.Positive, () =>
            {
                AssertEqual("node_modules\\@anthropic-ai\\claude-code\\cli.js", CliExecutableResolver.ShimTarget(NpmShim("node_modules\\@anthropic-ai\\claude-code\\cli.js")));
                AssertEqual("node_modules\\@openai\\codex\\bin\\codex.js", CliExecutableResolver.ShimTarget(NpmShim("node_modules\\@openai\\codex\\bin\\codex.js")));
                AssertEqual("node_modules\\@google\\gemini-cli\\dist\\index.js", CliExecutableResolver.ShimTarget(NpmShim("node_modules\\@google\\gemini-cli\\dist\\index.js")));
                AssertEqual("node_modules\\pkg\\bin\\tool.exe", CliExecutableResolver.ShimTarget("@ECHO off\r\n\"%~dp0\\node_modules\\pkg\\bin\\tool.exe\"   %*\r\n"));
                AssertNull(CliExecutableResolver.ShimTarget("@echo off\r\necho hello %*\r\n"), "a plain batch file is not a shim");
                AssertNull(CliExecutableResolver.ShimTarget(null));
            }));

            cases.Add(Case("windows_order_and_shim_resolution", "Windows rules probe .exe, .cmd, .bat before the sh script and run an npm shim as node plus its entry", TestTags.Positive, () =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-resolver-win");
                try
                {
                    string bin = Path.Combine(root, "npm");
                    Directory.CreateDirectory(Path.Combine(bin, "node_modules", "@anthropic-ai", "claude-code"));
                    File.WriteAllText(Path.Combine(bin, "node_modules", "@anthropic-ai", "claude-code", "cli.js"), "// entry");
                    File.WriteAllText(Path.Combine(bin, "claude"), "#!/bin/sh\n");
                    File.WriteAllText(Path.Combine(bin, "claude.cmd"), NpmShim("node_modules\\@anthropic-ai\\claude-code\\cli.js"));
                    File.WriteAllText(Path.Combine(bin, "node.exe"), "MZ");

                    CliExecutableResolver resolver = new CliExecutableResolver { WindowsRules = true, SearchPath = bin, IncludePersistedPath = false };
                    AssertEqual(Path.GetFullPath(Path.Combine(bin, "claude.cmd")), resolver.Find("claude"), ".cmd before the extensionless sh script");
                    ResolvedCliCommand resolved = resolver.ResolveForLaunch("claude");
                    AssertEqual(Path.Combine(Path.GetFullPath(bin), "node.exe"), resolved.FileName, "node.exe beside the shim");
                    AssertEqual(1, resolved.PrefixArguments.Count);
                    AssertEqual(Path.GetFullPath(Path.Combine(bin, "node_modules", "@anthropic-ai", "claude-code", "cli.js")), resolved.PrefixArguments[0], "the JavaScript entry comes first");

                    File.WriteAllText(Path.Combine(bin, "claude.exe"), "MZ");
                    AssertEqual(Path.GetFullPath(Path.Combine(bin, "claude.exe")), resolver.Find("claude"), ".exe before .cmd");
                    AssertEqual(0, resolver.ResolveForLaunch("claude").PrefixArguments.Count, "a native executable runs directly");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("non_shim_batch_refused_on_path", "A batch file found on PATH that is not an npm shim is refused; one named by explicit path runs as given", TestTags.Negative, () =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-resolver-batch");
                try
                {
                    string bin = Path.Combine(root, "bin");
                    Directory.CreateDirectory(bin);
                    string batch = Path.Combine(bin, "codex.bat");
                    File.WriteAllText(batch, "@echo off\r\necho %*\r\n");
                    CliExecutableResolver resolver = new CliExecutableResolver { WindowsRules = true, SearchPath = bin, IncludePersistedPath = false };
                    AssertThrows<CliLauncherNotSupportedException>(() => resolver.ResolveForLaunch("codex"), "refused on PATH");
                    AssertEqual(Path.GetFullPath(batch), resolver.ResolveForLaunch(batch).FileName, "an explicit path is the operator's choice");
                    resolver.RefuseNonShimBatchFiles = false;
                    AssertEqual(Path.GetFullPath(batch), resolver.ResolveForLaunch("codex").FileName, "configurable");

                    string missingTarget = Path.Combine(bin, "gemini.cmd");
                    File.WriteAllText(missingTarget, NpmShim("node_modules\\@google\\gemini-cli\\dist\\index.js"));
                    resolver.RefuseNonShimBatchFiles = true;
                    AssertThrows<CliLauncherNotSupportedException>(() => resolver.ResolveForLaunch("gemini"), "a shim whose target is missing");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("node_found_on_path", "Without node.exe beside the shim, node is found on the search path", TestTags.Positive, () =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-resolver-node");
                try
                {
                    string npm = Path.Combine(root, "npm");
                    string nodeDir = Path.Combine(root, "nodejs");
                    Directory.CreateDirectory(Path.Combine(npm, "node_modules", "@openai", "codex", "bin"));
                    Directory.CreateDirectory(nodeDir);
                    File.WriteAllText(Path.Combine(npm, "node_modules", "@openai", "codex", "bin", "codex.js"), "// entry");
                    File.WriteAllText(Path.Combine(npm, "codex.cmd"), NpmShim("node_modules\\@openai\\codex\\bin\\codex.js"));
                    File.WriteAllText(Path.Combine(nodeDir, "node.exe"), "MZ");
                    CliExecutableResolver resolver = new CliExecutableResolver { WindowsRules = true, SearchPath = npm + ";" + nodeDir, IncludePersistedPath = false };
                    ResolvedCliCommand resolved = resolver.ResolveForLaunch("codex");
                    AssertEqual(Path.GetFullPath(Path.Combine(nodeDir, "node.exe")), resolved.FileName);
                    AssertEqual(Path.GetFullPath(Path.Combine(npm, "node_modules", "@openai", "codex", "bin", "codex.js")), resolved.PrefixArguments[0]);
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("unix_rules", "Without Windows rules a command launches unchanged and Find needs the execute bit", TestTags.Positive, () =>
            {
                CliExecutableResolver resolver = new CliExecutableResolver { WindowsRules = false };
                AssertEqual("claude", resolver.ResolveForLaunch("claude").FileName, "unchanged");
                if (OperatingSystem.IsWindows()) return;
                string root = RuntimeLoginTestKit.NewRoot("armada-resolver-unix");
                try
                {
                    string bin = Path.Combine(root, "bin");
                    Directory.CreateDirectory(bin);
                    string tool = Path.Combine(bin, "tool");
                    File.WriteAllText(tool, "#!/bin/sh\n");
                    resolver.SearchPath = bin;
                    AssertNull(resolver.Find("tool"), "not executable");
                    File.SetUnixFileMode(tool, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                    AssertEqual(tool, resolver.Find("tool"));
                    AssertEqual(tool, HarborRuntimeDetector.ResolveOnPath("tool", bin, false), "the Harbor detector uses the same resolver");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.ExecutableResolver",
                displayName: "CLI Executable Resolver",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static string NpmShim(string target)
        {
            // The shape npm 10 writes for a global CLI.
            return "@ECHO off\r\n"
                + "GOTO start\r\n"
                + ":find_dp0\r\n"
                + "SET dp0=%~dp0\r\n"
                + "EXIT /b\r\n"
                + ":start\r\n"
                + "SETLOCAL\r\n"
                + "CALL :find_dp0\r\n"
                + "\r\n"
                + "IF EXIST \"%dp0%\\node.exe\" (\r\n"
                + "  SET \"_prog=%dp0%\\node.exe\"\r\n"
                + ") ELSE (\r\n"
                + "  SET \"_prog=node\"\r\n"
                + "  SET PATHEXT=%PATHEXT:;.JS;=;%\r\n"
                + ")\r\n"
                + "\r\n"
                + "endLocal & goto #_undefined_# 2>NUL || title %COMSPEC% & \"%_prog%\"  \"%dp0%\\" + target + "\" %*\r\n";
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.ExecutableResolver",
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
        }

        #endregion
    }
}

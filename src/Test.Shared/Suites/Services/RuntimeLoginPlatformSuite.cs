namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <see cref="IRuntimeLoginPlatform"/> on every OS (ML-2.11 to ML-2.13): home and managed root, ~ and variable expansion,
    /// case rules, UNC rejection, long paths, owner-only directories and files, atomic writes, bounded reads and link
    /// rejection. Path rules of every platform are string logic and run on any host; file system cases run on the host's
    /// own platform.
    /// </summary>
    public sealed class RuntimeLoginPlatformSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("current_host_platform", "The current host gets its own platform", TestTags.Positive, () =>
            {
                IRuntimeLoginPlatform platform = RuntimeLoginPlatforms.ForCurrentHost();
                HostPlatformEnum expected = OperatingSystem.IsWindows() ? HostPlatformEnum.Windows : OperatingSystem.IsMacOS() ? HostPlatformEnum.MacOs : HostPlatformEnum.Linux;
                AssertEqual(expected, platform.Platform);
                AssertEqual(Path.Combine(platform.HomeDirectory, ".armada", "logins"), platform.ManagedRoot, "managed root under the home");
                AssertTrue(RuntimeLoginPlatforms.For(HostPlatformEnum.Windows) is WindowsRuntimeLoginPlatform);
                AssertTrue(RuntimeLoginPlatforms.For(HostPlatformEnum.MacOs) is MacOsRuntimeLoginPlatform);
                AssertTrue(RuntimeLoginPlatforms.For(HostPlatformEnum.Linux) is LinuxRuntimeLoginPlatform);
            }));

            cases.Add(Case("managed_root_overridable", "The managed root can be overridden and reset", TestTags.Positive, () =>
            {
                LinuxRuntimeLoginPlatform platform = new LinuxRuntimeLoginPlatform { HomeDirectory = "/home/tester" };
                AssertEqual(Path.Combine("/home/tester", ".armada", "logins"), platform.ManagedRoot);
                platform.ManagedRoot = "/srv/armada-logins";
                AssertEqual("/srv/armada-logins", platform.ManagedRoot);
                platform.ManagedRoot = null!;
                AssertEqual(Path.Combine("/home/tester", ".armada", "logins"), platform.ManagedRoot, "null resets");
            }));

            cases.Add(Case("unix_expansion", "macOS and Linux expand ~, $VAR and ${VAR}; unknown variables stay", TestTags.Positive, () =>
            {
                Dictionary<string, string> env = new Dictionary<string, string> { ["LOGINS"] = "/data/logins", ["USER_NAME"] = "tester" };
                foreach (RuntimeLoginPlatformBase platform in new RuntimeLoginPlatformBase[] { new LinuxRuntimeLoginPlatform(), new MacOsRuntimeLoginPlatform() })
                {
                    platform.HomeDirectory = "/home/tester";
                    platform.EnvironmentLookup = name => env.TryGetValue(name, out string? value) ? value : null;
                    AssertEqual("/home/tester", platform.ExpandPath("~"));
                    AssertEqual(Path.Combine("/home/tester", ".armada/logins/a"), platform.ExpandPath("~/.armada/logins/a"));
                    AssertEqual("/data/logins/claude", platform.ExpandPath("$LOGINS/claude"));
                    AssertEqual("/data/logins/tester", platform.ExpandPath("${LOGINS}/${USER_NAME}"));
                    AssertEqual("/home/tester/x", platform.ExpandPath("$HOME/x"), "HOME falls back to the configured home");
                    AssertEqual("$MISSING/x", platform.ExpandPath("$MISSING/x"));
                    AssertEqual("~other/x", platform.ExpandPath("~other/x"), "only a bare ~ or ~/ expands");
                    AssertFalse(platform.IsNetworkPath("//server/share"), "no network syntax on Unix");
                }
            }));

            cases.Add(Case("windows_expansion_and_unc", "Windows expands %VAR%, ~ and $HOME, rejects UNC paths and adds \\\\?\\ for long paths", TestTags.Positive, () =>
            {
                Dictionary<string, string> env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["LOCALAPPDATA"] = "C:\\Users\\tester\\AppData\\Local" };
                WindowsRuntimeLoginPlatform platform = new WindowsRuntimeLoginPlatform
                {
                    HomeDirectory = "C:\\Users\\tester",
                    EnvironmentLookup = name => env.TryGetValue(name, out string? value) ? value : null
                };
                AssertEqual("C:\\Users\\tester\\AppData\\Local\\armada", platform.ExpandPath("%LOCALAPPDATA%\\armada"));
                AssertEqual("C:\\Users\\tester\\.armada", platform.ExpandPath("%USERPROFILE%\\.armada"), "USERPROFILE falls back to the configured home");
                AssertEqual("C:\\Users\\tester\\x", platform.ExpandPath("$HOME\\x"));
                AssertEqual("%NOPE%\\x", platform.ExpandPath("%NOPE%\\x"));
                AssertTrue(platform.IsNetworkPath("\\\\server\\share\\logins"), "UNC");
                AssertTrue(platform.IsNetworkPath("//server/share/logins"), "forward-slash UNC");
                AssertTrue(platform.IsNetworkPath("\\\\?\\UNC\\server\\share"), "long UNC");
                AssertFalse(platform.IsNetworkPath("\\\\?\\C:\\Users\\tester"), "a long local path is local");
                AssertFalse(platform.IsNetworkPath("C:\\Users\\tester"), "a drive path is local");
                AssertEqual(StringComparison.OrdinalIgnoreCase, platform.PathComparison);
                AssertTrue(platform.PathsEqual("C:\\Users\\Tester\\.armada\\", "c:\\users\\tester\\.armada"), "case-insensitive, trailing separator ignored");
                string longPath = "C:\\" + new string('a', 300);
                AssertEqual("\\\\?\\" + longPath, platform.ToIoPath(longPath));
                AssertEqual("C:\\short", platform.ToIoPath("C:\\short"));
                AssertThrows<ArgumentException>(() => platform.ResolveDirectory("\\\\server\\share\\logins"), "UNC refused by default");
                Dictionary<string, string> home = platform.HomeVariables("C:\\logins\\cursor");
                AssertEqual("C:\\logins\\cursor", home["HOME"]);
                AssertEqual("C:\\logins\\cursor", home["USERPROFILE"]);
            }));

            cases.Add(Case("case_rules", "macOS compares case-insensitively by default, Linux ordinally", TestTags.Positive, () =>
            {
                MacOsRuntimeLoginPlatform mac = new MacOsRuntimeLoginPlatform();
                AssertTrue(mac.PathsEqual("/Users/Tester/.armada/logins", "/users/tester/.armada/logins/"));
                mac.CaseSensitiveVolume = true;
                AssertFalse(mac.PathsEqual("/Users/Tester", "/users/tester"));
                LinuxRuntimeLoginPlatform linux = new LinuxRuntimeLoginPlatform();
                AssertFalse(linux.PathsEqual("/home/Tester", "/home/tester"));
                AssertTrue(linux.PathsEqual("/home/tester/", "/home/tester"));
            }));

            cases.Add(Case("resolve_directory_on_host", "Directories resolve to absolute paths on this host; relative paths are refused", TestTags.Negative, () =>
            {
                IRuntimeLoginPlatform platform = RuntimeLoginPlatforms.For(RuntimeLoginPlatforms.CurrentPlatform());
                string temp = Path.Combine(Path.GetTempPath(), "armada-resolve");
                AssertEqual(Path.GetFullPath(temp), platform.ResolveDirectory(temp + Path.DirectorySeparatorChar));
                AssertThrows<ArgumentException>(() => platform.ResolveDirectory("relative" + Path.DirectorySeparatorChar + "dir"), "relative");
                AssertThrows<ArgumentNullException>(() => platform.ResolveDirectory(" "), "empty");
                AssertEqual(Path.Combine(platform.HomeDirectory, ".armada", "logins", "a"), platform.ResolveDirectory("~" + Path.DirectorySeparatorChar + Path.Combine(".armada", "logins", "a")));
            }));

            cases.Add(Case("private_directory_and_file", "Private directories and files are owner-only, written atomically and read with a size bound", TestTags.Positive, () =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-private");
                try
                {
                    IRuntimeLoginPlatform platform = RuntimeLoginPlatforms.For(RuntimeLoginPlatforms.CurrentPlatform());
                    string directory = Path.Combine(root, "nested", "login");
                    platform.CreatePrivateDirectory(directory);
                    AssertTrue(Directory.Exists(directory), "created with parents");
                    AssertNull(platform.AccessWarning(directory), "a new directory is owner-only");
                    string file = Path.Combine(directory, "armada-api-key");
                    platform.WritePrivateFile(file, "first");
                    platform.WritePrivateFile(file, "second");
                    AssertEqual("second", platform.ReadPrivateFile(file, 1024), "replaced atomically");
                    AssertEqual(1, Directory.GetFiles(directory).Length, "no temporary file left behind");
                    AssertThrows<InvalidDataException>(() => platform.ReadPrivateFile(file, 3), "size bound");
                    AssertThrows<FileNotFoundException>(() => platform.ReadPrivateFile(Path.Combine(directory, "missing"), 1024));
                    if (!OperatingSystem.IsWindows())
                    {
                        AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(directory), "directory 0700");
                        AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file), "file 0600");
                        string open = Path.Combine(root, "open");
                        Directory.CreateDirectory(open);
                        File.SetUnixFileMode(open, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
                        AssertNotNull(platform.AccessWarning(open), "a readable directory warns");
                        platform.CreatePrivateDirectory(open);
                        AssertNotNull(platform.AccessWarning(open), "an existing directory is warned about, never silently fixed");
                    }
                    else
                    {
                        AssertNull(platform.AccessWarning(directory), "the ACL grants only the current user");
                    }
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("links_rejected", "A path through a symbolic link is refused (where the host can create one)", TestTags.Negative, () =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-links");
                try
                {
                    IRuntimeLoginPlatform platform = RuntimeLoginPlatforms.For(RuntimeLoginPlatforms.CurrentPlatform());
                    string real = Path.Combine(root, "real");
                    Directory.CreateDirectory(real);
                    string link = Path.Combine(root, "link");
                    try
                    {
                        Directory.CreateSymbolicLink(link, real);
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                    {
                        // Windows without Developer Mode or elevation cannot create a symbolic link; nothing to test.
                        return;
                    }

                    AssertThrows<IOException>(() => platform.EnsureNoLinks(Path.Combine(link, "login")), "through a link");
                    AssertThrows<IOException>(() => platform.CreatePrivateDirectory(Path.Combine(link, "login")), "create through a link");
                    AssertThrows<IOException>(() => platform.WritePrivateFile(Path.Combine(link, "key"), "x"), "write through a link");
                    platform.EnsureNoLinks(Path.Combine(real, "login"));
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("login_directory_containment", "ML-13.7: a missing login directory is created only under the home directory or the managed root; a traversing path is resolved first and refused, an existing directory chosen elsewhere is allowed, and an API key is never written to a refused path", TestTags.Negative, () =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-contain");
                try
                {
                    RuntimeLoginPlatformBase platform = (RuntimeLoginPlatformBase)RuntimeLoginPlatforms.For(RuntimeLoginPlatforms.CurrentPlatform());
                    string home = Path.Combine(root, "home");
                    Directory.CreateDirectory(home);
                    platform.HomeDirectory = home;
                    platform.ManagedRoot = Path.Combine(root, "data", "logins");

                    string underHome = Path.Combine(home, "logins", "a");
                    platform.CreateLoginDirectory(underHome);
                    AssertTrue(Directory.Exists(underHome), "under the home directory");
                    string underManaged = Path.Combine(root, "data", "logins", "rlg_x");
                    platform.CreateLoginDirectory(underManaged);
                    AssertTrue(Directory.Exists(underManaged), "under the managed root");

                    string outside = Path.Combine(root, "elsewhere", "login");
                    AssertThrows<ArgumentException>(() => platform.CreateLoginDirectory(outside), "a missing directory outside");
                    AssertFalse(Directory.Exists(Path.Combine(root, "elsewhere")), "nothing was created");
                    string traversing = platform.ResolveDirectory(Path.Combine(home, "..", "escape", "login"));
                    AssertThrows<ArgumentException>(() => platform.CreateLoginDirectory(traversing), "a path that climbs out of the home directory");
                    AssertThrows<ArgumentException>(() => platform.EnsureLoginDirectoryAllowed(Path.Combine(root, "homesick", "login")), "a sibling sharing the home prefix is not under it");
                    AssertFalse(Directory.Exists(Path.Combine(root, "escape")), "nothing was created");

                    string chosen = Path.Combine(root, "chosen");
                    Directory.CreateDirectory(chosen);
                    platform.CreateLoginDirectory(chosen);
                    platform.EnsureLoginDirectoryAllowed(chosen);

                    RuntimeLoginSecretWriter writer = new RuntimeLoginSecretWriter(new RuntimeLoginEnvironmentPlanner(null, platform), new RuntimeLoginLeases());
                    AssertThrows<ArgumentException>(() => writer.Write(AgentRuntimeEnum.Codex, "rlg_contain", outside, "sk-contain-1234"), "no key outside");
                    AssertFalse(Directory.Exists(outside), "the key directory was not created");
                    AssertEqual("1234", writer.Write(AgentRuntimeEnum.Codex, "rlg_contain", chosen, "sk-contain-1234").ApiKeyPreview, "an existing chosen directory takes the key");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.RuntimeLoginPlatform",
                displayName: "Runtime Login Platform",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.RuntimeLoginPlatform",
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

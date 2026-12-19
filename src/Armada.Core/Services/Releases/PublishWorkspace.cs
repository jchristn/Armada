namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The workspace of a Publish stage (AG-8.12): the verified files, a home directory of its own and one script for each push.
    /// What it holds follows from the release alone, so it can be checked again at any time.
    /// </summary>
    public static class PublishWorkspace
    {
        /// <summary>
        /// Folder of the private home directory.
        /// </summary>
        public const string HomeFolder = "home";

        /// <summary>
        /// The pushes of a release to one registry, in order.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="intents">The publish intents that still need a push.</param>
        /// <param name="grant">How the key is delivered, or null for a registry without one.</param>
        /// <param name="tag">Tag of the version.</param>
        /// <param name="windows">Whether the scripts run on Windows.</param>
        /// <returns>The steps.</returns>
        public static List<PublishStep> Plan(ReleaseRun run, PackageRegistry registry, IReadOnlyCollection<PublishIntent> intents, ReleaseKeyGrant? grant, string tag, bool windows)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(intents);
            RegistryKindRule rule = RegistryKindRules.For(registry.Kind);
            List<PublishStep> steps = new List<PublishStep>();
            foreach (ReleasePackage package in run.Packages.Where(p => p.RegistryId == registry.Id && intents.Any(i => i.Id == p.PublishIntentId && !Taken(i, p.FileName))).OrderBy(p => p.Ordinal))
            {
                string template = registry.Packages.FirstOrDefault(p => p.VesselId == run.VesselId && p.Package == package.Package)?.PublishCommand ?? rule.PublishCommand;
                string command = RegistryKindRules.Fill(template.Replace("{tag}", RegistryKindRules.Plain(tag, "tag"), StringComparison.Ordinal), registry, package.Package, run.ApprovedVersion ?? "", package.FileName);
                steps.Add(new PublishStep
                {
                    Script = "publish-" + (steps.Count + 1) + (windows ? ".cmd" : ".sh"), Command = command, FileName = package.FileName, Sha256 = package.Sha256 ?? "", Package = package.Package,
                    Content = windows ? WindowsScript(command, rule, grant) : ShellScript(command, rule, grant)
                });
            }

            return steps;
        }

        /// <summary>
        /// Write a home directory that holds nothing but what the tool of a registry needs. It names the key's variable and never its value.
        /// </summary>
        /// <param name="directory">Directory the folder is made in.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="push">Whether it is for a push.</param>
        /// <returns>The variables that point a tool at it.</returns>
        public static Dictionary<string, string> WriteHome(string directory, PackageRegistry registry, bool push)
        {
            ArgumentNullException.ThrowIfNull(registry);
            string home = Path.Combine(directory, HomeFolder);
            if (Directory.Exists(home)) Directory.Delete(home, true);
            Directory.CreateDirectory(home);
            string url = push && !String.IsNullOrWhiteSpace(registry.PublishUrl) ? registry.PublishUrl! : registry.Url;
            if (registry.Kind == RegistryKindEnum.Npm && Uri.TryCreate(url, UriKind.Absolute, out Uri? npm))
            {
                string at = "//" + npm.Authority + npm.AbsolutePath.TrimEnd('/') + "/";
                File.WriteAllText(Path.Combine(home, ".npmrc"), "registry=" + url + "\n" + (registry.SecretId == null ? at + ":_authToken=none\n" : at + ":_authToken=${" + RegistryKindRules.For(registry.Kind).KeyVariable + "}\n"));
            }

            if (registry.Kind == RegistryKindEnum.NuGet)
            {
                bool clear = Uri.TryCreate(url, UriKind.Absolute, out Uri? feed) && feed.Scheme == Uri.UriSchemeHttp && feed.IsLoopback;
                string folder = Path.Combine(home, ".nuget", "NuGet");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "NuGet.Config"), "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<configuration>\n  <packageSources>\n    <clear />\n    <add key=\"release\" value=\""
                    + System.Security.SecurityElement.Escape(url) + "\"" + (clear ? " allowInsecureConnections=\"true\"" : "") + " />\n  </packageSources>\n</configuration>\n");
            }

            return new Dictionary<string, string>
            {
                ["HOME"] = home, ["USERPROFILE"] = home, ["XDG_CONFIG_HOME"] = Path.Combine(home, ".config"), ["DOTNET_CLI_HOME"] = home, ["NUGET_PACKAGES"] = Path.Combine(home, ".nuget", "packages"),
                ["npm_config_userconfig"] = Path.Combine(home, ".npmrc"), ["npm_config_cache"] = Path.Combine(home, ".npm"), ["DOCKER_CONFIG"] = Path.Combine(home, ".docker"), ["TWINE_USERNAME"] = "__token__",
                ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["DOTNET_NOLOGO"] = "1", ["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1", ["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false", ["npm_config_update_notifier"] = "false", ["PIP_DISABLE_PIP_VERSION_CHECK"] = "1", ["PIP_CONFIG_FILE"] = Path.Combine(home, "pip.conf")
            };
        }

        /// <summary>
        /// Write the files and scripts of a stage into its empty workspace.
        /// </summary>
        /// <param name="directory">The workspace.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="steps">The steps.</param>
        /// <param name="read">Reads the verified file of a step.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ReleaseBlockedException">Thrown when a file is not the one that was verified.</exception>
        public static async System.Threading.Tasks.Task WriteAsync(string directory, PackageRegistry registry, IReadOnlyList<PublishStep> steps, Func<PublishStep, System.Threading.Tasks.Task<byte[]>> read)
        {
            ArgumentNullException.ThrowIfNull(steps);
            ArgumentNullException.ThrowIfNull(read);
            WriteHome(directory, registry, true);
            foreach (PublishStep step in steps)
            {
                byte[] data = await read(step).ConfigureAwait(false);
                if (!String.Equals(ReleaseArtifactDigests.Sha256(data), step.Sha256, StringComparison.Ordinal)) throw new ReleaseBlockedException(ReleaseConditionEnum.ArtifactHashes, "The stored file " + step.FileName + " is not the one that was verified.");
                await File.WriteAllBytesAsync(Path.Combine(directory, step.FileName), data).ConfigureAwait(false);
                string script = Path.Combine(directory, step.Script);
                await File.WriteAllTextAsync(script, step.Content).ConfigureAwait(false);
                if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            }
        }

        /// <summary>
        /// What differs between a workspace and its step, or null when both the script and the file are as they were written.
        /// </summary>
        /// <param name="directory">The workspace.</param>
        /// <param name="step">The step.</param>
        /// <returns>The difference, or null.</returns>
        public static string? Difference(string directory, PublishStep step)
        {
            ArgumentNullException.ThrowIfNull(step);
            string script = Path.Combine(directory, step.Script);
            string file = Path.Combine(directory, step.FileName);
            if (!File.Exists(script) || File.ReadAllText(script) != step.Content) return step.Script + " is not as Armada wrote it.";
            if (!File.Exists(file)) return step.FileName + " is gone.";
            using FileStream stream = File.OpenRead(file);
            return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant() == step.Sha256 ? null : step.FileName + " is not the file that was verified.";
        }

        /// <summary>
        /// Remove the scripts, the files and the home directory once the stage ended, so nothing there can be run again.
        /// </summary>
        /// <param name="directory">The workspace.</param>
        public static void Clear(string directory)
        {
            if (!Directory.Exists(directory)) return;
            foreach (string script in Directory.GetFiles(directory, "publish-*")) File.Delete(script);
            string home = Path.Combine(directory, HomeFolder);
            if (Directory.Exists(home)) Directory.Delete(home, true);
        }

        /// <summary>
        /// Whether the registry is known to hold a file of an intent. A registry that takes each file once refuses it a second time.
        /// </summary>
        /// <param name="intent">The publish intent.</param>
        /// <param name="file">File name.</param>
        /// <returns>True when it is there.</returns>
        public static bool Taken(PublishIntent intent, string file)
        {
            ArgumentNullException.ThrowIfNull(intent);
            return intent.Parts.Any(p => p.State == PublishIntentPartStateEnum.Pushed && String.Equals(p.Name, file, StringComparison.OrdinalIgnoreCase));
        }

        private static string ShellScript(string command, RegistryKindRule rule, ReleaseKeyGrant? grant)
        {
            StringBuilder text = new StringBuilder("#!/bin/sh\nset -eu\ncd \"$(dirname \"$0\")\"\n");
            text.Append("export HOME=\"$PWD/home\"\nexport XDG_CONFIG_HOME=\"$HOME/.config\" DOTNET_CLI_HOME=\"$HOME\" NUGET_PACKAGES=\"$HOME/.nuget/packages\"\n");
            text.Append("export npm_config_userconfig=\"$HOME/.npmrc\" npm_config_cache=\"$HOME/.npm\" npm_config_update_notifier=false DOCKER_CONFIG=\"$HOME/.docker\" TWINE_USERNAME=__token__\n");
            text.Append("export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false\n");
            if (grant?.Variable != null)
            {
                if (grant.FilePath) text.Append(rule.KeyVariable).Append("=\"$(cat \"$").Append(grant.Variable).Append("\")\"\nexport ").Append(rule.KeyVariable).Append('\n');
                else if (grant.Variable != rule.KeyVariable) text.Append("export ").Append(rule.KeyVariable).Append("=\"$").Append(grant.Variable).Append("\"\n");
            }

            // A registry that takes a push without a key still gets a command that names one.
            text.Append("export ").Append(rule.KeyVariable).Append("=\"${").Append(rule.KeyVariable).Append(":-none}\"\n");
            return text.Append(command).Append('\n').ToString();
        }

        private static string WindowsScript(string command, RegistryKindRule rule, ReleaseKeyGrant? grant)
        {
            StringBuilder text = new StringBuilder("@echo off\r\ncd /d \"%~dp0\"\r\nset \"HOME=%CD%\\home\"\r\nset \"USERPROFILE=%CD%\\home\"\r\nset \"DOTNET_CLI_HOME=%CD%\\home\"\r\nset \"NUGET_PACKAGES=%CD%\\home\\.nuget\\packages\"\r\n");
            text.Append("set \"npm_config_userconfig=%CD%\\home\\.npmrc\"\r\nset \"npm_config_cache=%CD%\\home\\.npm\"\r\nset \"DOCKER_CONFIG=%CD%\\home\\.docker\"\r\nset \"TWINE_USERNAME=__token__\"\r\n");
            if (grant?.Variable != null)
            {
                if (grant.FilePath) text.Append("set /p ").Append(rule.KeyVariable).Append("=<\"%").Append(grant.Variable).Append("%\"\r\n");
                else if (grant.Variable != rule.KeyVariable) text.Append("set \"").Append(rule.KeyVariable).Append("=%").Append(grant.Variable).Append("%\"\r\n");
            }

            text.Append("set \"DOTNET_GENERATE_ASPNET_CERTIFICATE=false\"\r\nif not defined ").Append(rule.KeyVariable).Append(" set \"").Append(rule.KeyVariable).Append("=none\"\r\n");
            return text.Append(command.Replace("$" + rule.KeyVariable, "%" + rule.KeyVariable + "%", StringComparison.Ordinal)).Append("\r\n").ToString();
        }
    }
}

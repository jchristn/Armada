namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;

    /// <summary>
    /// A small repository on disk: a bare one that stands for the remote, and a checkout that missions land in.
    /// </summary>
    public sealed class DemoRepository
    {
        /// <summary>
        /// Path of the bare repository.
        /// </summary>
        public string Remote { get; }

        /// <summary>
        /// Path of the checkout.
        /// </summary>
        public string Checkout { get; }

        private DemoRepository(string remote, string checkout)
        {
            Remote = remote;
            Checkout = checkout;
        }

        /// <summary>
        /// Create a repository with a short history.
        /// </summary>
        /// <param name="root">Folder that holds the remotes and the checkouts.</param>
        /// <param name="name">Name.</param>
        /// <param name="files">Files and their contents, one commit each.</param>
        /// <param name="started">Time of the first commit.</param>
        /// <returns>The repository.</returns>
        /// <exception cref="InvalidOperationException">Thrown when git fails.</exception>
        public static DemoRepository Create(string root, string name, Dictionary<string, string> files, DateTime started)
        {
            ArgumentNullException.ThrowIfNull(files);
            string remote = Path.Combine(root, "remotes", name + ".git");
            string checkout = Path.Combine(root, "checkouts", name);
            Directory.CreateDirectory(remote);
            Directory.CreateDirectory(Path.GetDirectoryName(checkout)!);
            Git(remote, started, "init", "--bare", "--initial-branch=main", ".");
            Git(root, started, "clone", "--quiet", remote, checkout);
            Git(checkout, started, "config", "user.name", "Dana Whitlock");
            Git(checkout, started, "config", "user.email", "dana@example.com");
            Git(checkout, started, "checkout", "-B", "main");
            int commit = 0;
            foreach (KeyValuePair<string, string> file in files)
            {
                string path = Path.Combine(checkout, file.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, file.Value);
                Git(checkout, started, "add", "-A");
                Git(checkout, started.AddHours(5 * commit++), "commit", "--quiet", "--no-gpg-sign", "-m", "Add " + file.Key);
            }

            Git(checkout, started, "push", "--quiet", "origin", "main");
            return new DemoRepository(remote, checkout);
        }

        /// <summary>
        /// Commit a changed file and push it.
        /// </summary>
        /// <param name="file">File.</param>
        /// <param name="content">New content.</param>
        /// <param name="message">Commit message.</param>
        /// <param name="when">Time of the commit.</param>
        /// <param name="tag">Tag to put on the commit before it, or null.</param>
        public void Change(string file, string content, string message, DateTime when, string? tag = null)
        {
            if (tag != null) Git(Checkout, when, "tag", tag);
            File.WriteAllText(Path.Combine(Checkout, file), content);
            Git(Checkout, when, "add", "-A");
            Git(Checkout, when, "commit", "--quiet", "--no-gpg-sign", "-m", message);
            Git(Checkout, when, "push", "--quiet", "--tags", "origin", "main");
        }

        private static void Git(string directory, DateTime when, params string[] arguments)
        {
            ProcessStartInfo start = new ProcessStartInfo("git") { WorkingDirectory = directory, RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
            foreach (string argument in arguments) start.ArgumentList.Add(argument);
            start.Environment["GIT_AUTHOR_DATE"] = start.Environment["GIT_COMMITTER_DATE"] = when.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture);
            start.Environment["GIT_CONFIG_GLOBAL"] = "/dev/null";
            if (OperatingSystem.IsWindows()) start.Environment["GIT_CONFIG_GLOBAL"] = "NUL";
            using Process git = Process.Start(start) ?? throw new InvalidOperationException("git did not start.");
            string error = git.StandardError.ReadToEnd();
            git.WaitForExit();
            if (git.ExitCode != 0) throw new InvalidOperationException("git " + String.Join(" ", arguments) + " failed: " + error.Trim());
        }
    }
}

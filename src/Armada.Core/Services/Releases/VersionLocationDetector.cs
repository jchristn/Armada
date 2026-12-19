namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Suggests where a repository writes its version (AG-8.11). A person confirms the list.
    /// </summary>
    public static class VersionLocationDetector
    {
        /// <summary>
        /// Most files that are read for one repository.
        /// </summary>
        public const int MaxFiles = 200;

        private const string _Semver = @"(\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?)";

        /// <summary>
        /// Look through the files of a repository.
        /// </summary>
        /// <param name="paths">Paths of its files.</param>
        /// <param name="read">Reads a file.</param>
        /// <returns>The places that hold a version now.</returns>
        public static async Task<List<VersionLocation>> DetectAsync(IEnumerable<string> paths, Func<string, Task<string?>> read)
        {
            ArgumentNullException.ThrowIfNull(paths);
            ArgumentNullException.ThrowIfNull(read);
            List<VersionLocation> found = new List<VersionLocation>();
            int files = 0;
            foreach (string path in paths.Where(p => !Skipped(p)).OrderBy(p => p.Count(c => c == '/')).ThenBy(p => p, StringComparer.Ordinal))
            {
                List<VersionLocation> candidates = Candidates(path);
                if (candidates.Count == 0) continue;
                if (++files > MaxFiles) break;
                string? text = await read(path).ConfigureAwait(false);
                found.AddRange(candidates.Where(c => VersionGuard.Read(c, text) != null));
            }

            for (int i = 0; i < found.Count; i++) found[i].Ordinal = i;
            return found;
        }

        private static bool Skipped(string path)
        {
            return path.Split('/').Any(p => p == "node_modules" || p == "vendor" || p == "dist" || p == "bin" || p == "obj" || p == "testdata" || p == "fixtures" || p == "examples");
        }

        private static List<VersionLocation> Candidates(string path)
        {
            List<VersionLocation> list = new List<VersionLocation>();
            string name = path.Split('/').Last();
            string lower = name.ToLowerInvariant();
            if (lower.EndsWith(".csproj", StringComparison.Ordinal) || lower.EndsWith(".fsproj", StringComparison.Ordinal) || lower == "directory.build.props")
            {
                list.Add(At(path, "<Version>\\s*" + _Semver + "\\s*</Version>", "Package version"));
                list.Add(At(path, "<VersionPrefix>\\s*" + _Semver + "\\s*</VersionPrefix>", "Package version"));
            }
            else if (lower == "package.json") list.Add(At(path, "^\\s*\"version\"\\s*:\\s*\"" + _Semver + "\"", "npm package version"));
            else if (lower == "pyproject.toml") list.Add(At(path, "^version\\s*=\\s*[\"']([0-9][^\"']*)[\"']", "Python project version"));
            else if (lower == "setup.cfg") list.Add(At(path, "^version\\s*=\\s*([0-9]\\S*)", "Python package version"));
            else if (lower == "__init__.py" || lower == "_version.py" || lower == "version.py") list.Add(At(path, "^__version__\\s*=\\s*[\"']([0-9][^\"']*)[\"']", "Python module version"));
            else if (lower == "cargo.toml") list.Add(At(path, "^version\\s*=\\s*\"" + _Semver + "\"", "Crate version"));
            else if (lower == "chart.yaml") list.Add(At(path, "^version:\\s*" + _Semver, "Chart version"));
            else if (lower == "version" || lower == "version.txt") list.Add(At(path, "^v?" + _Semver + "\\s*$", "Version file"));
            else if (lower == "dockerfile") list.Add(At(path, "org\\.opencontainers\\.image\\.version=\"?" + _Semver, "Image label"));
            return list;
        }

        private static VersionLocation At(string path, string pattern, string description)
        {
            return new VersionLocation { Path = path, Pattern = pattern, Description = description };
        }
    }
}

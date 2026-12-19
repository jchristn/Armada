namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Xml;
    using System.Xml.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using YamlDotNet.Core;
    using YamlDotNet.Serialization;
    using YamlDotNet.Serialization.NamingConventions;

    /// <summary>
    /// Finds the packages a repository publishes and uses in its manifests (AG-8.16): .NET project files and central package
    /// versions, package.json, Python requirements and pyproject.toml, Dockerfile base images, and the images a compose file
    /// builds. The files come from repositories that agents write, so they are data: nothing in them is run, no document type
    /// is expanded, and a file that cannot be read is reported and passed over. Pure and thread safe.
    /// </summary>
    public static class PackageManifestParser
    {
        /// <summary>
        /// Largest manifest that is read, in characters.
        /// </summary>
        public const int MaxFileLength = 1048576;

        private static readonly Regex _Requirement = new Regex(@"^([A-Za-z0-9](?:[A-Za-z0-9._-]*[A-Za-z0-9])?)\s*(?:\[[^\]]*\])?\s*(.*)$", RegexOptions.Compiled);
        private static readonly Regex _From = new Regex(@"^\s*FROM\s+(?:--\S+\s+)*(\S+)(?:\s+AS\s+(\S+))?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex _ComposeName = new Regex(@"^(docker-)?compose(\.[A-Za-z0-9_-]+)?\.ya?ml$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex _RequirementsName = new Regex(@"^requirements[A-Za-z0-9_.-]*\.txt$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        // Names and versions end up in the brief of an update, so only what a registry accepts as a name gets through: no spaces,
        // no line breaks and nothing that reads as a sentence.
        private static readonly Regex _SafeName = new Regex(@"^@?[A-Za-z0-9][A-Za-z0-9._/:+-]{0,213}$", RegexOptions.Compiled);
        private static readonly Regex _SafeSpec = new Regex(@"^[A-Za-z0-9.,*^~<>=!|@:+\-\[\]() ]{1,100}$", RegexOptions.Compiled);
        private static readonly string[] _SkippedFolders = new[] { "node_modules", "bin", "obj", "vendor", "third_party", ".venv", "site-packages" };

        /// <summary>
        /// Whether a path of a repository is a manifest this class reads. Folders of installed packages are passed over.
        /// </summary>
        /// <param name="path">Path from the root of the repository.</param>
        /// <returns>True when it is.</returns>
        /// <exception cref="ArgumentNullException">path is null.</exception>
        public static bool IsManifest(string path)
        {
            ArgumentNullException.ThrowIfNull(path);
            string[] parts = path.Split('/');
            if (parts.Take(parts.Length - 1).Any(p => _SkippedFolders.Contains(p, StringComparer.OrdinalIgnoreCase))) return false;
            string name = parts[parts.Length - 1];
            return IsMsBuild(name) || name == "package.json" || name == "pyproject.toml" || _RequirementsName.IsMatch(name) || IsDockerfile(name) || _ComposeName.IsMatch(name);
        }

        /// <summary>
        /// Read the manifests of one repository.
        /// </summary>
        /// <param name="files">Its manifests.</param>
        /// <returns>What they say.</returns>
        /// <exception cref="ArgumentNullException">files is null.</exception>
        public static PackageManifest Parse(IReadOnlyCollection<ManifestFile> files)
        {
            ArgumentNullException.ThrowIfNull(files);
            PackageManifest manifest = new PackageManifest();
            Dictionary<string, Dictionary<string, string>> central = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            List<KeyValuePair<string, XDocument>> projects = new List<KeyValuePair<string, XDocument>>();
            foreach (ManifestFile file in files.OrderBy(f => f.Path, StringComparer.Ordinal))
            {
                if (file.Text.Length > MaxFileLength)
                {
                    manifest.Problems.Add(file.Path + " is larger than " + MaxFileLength + " characters.");
                    continue;
                }

                string name = file.Path.Substring(file.Path.LastIndexOf('/') + 1);
                try
                {
                    if (IsMsBuild(name))
                    {
                        XDocument document = ReadXml(file.Text);
                        if (name.Equals("Directory.Packages.props", StringComparison.OrdinalIgnoreCase)) central[Folder(file.Path)] = CentralVersions(document);
                        projects.Add(new KeyValuePair<string, XDocument>(file.Path, document));
                    }
                    else if (name == "package.json") ReadNpm(file, manifest);
                    else if (name == "pyproject.toml") ReadPythonProject(file, manifest);
                    else if (_RequirementsName.IsMatch(name)) ReadRequirements(file, manifest);
                    else if (_ComposeName.IsMatch(name)) ReadCompose(file, manifest);
                    else if (IsDockerfile(name)) ReadDockerfile(file, manifest);
                }
                catch (Exception e) when (e is XmlException || e is JsonException || e is YamlException)
                {
                    manifest.Problems.Add(file.Path + " could not be read: " + e.GetType().Name + ".");
                }
            }

            foreach (KeyValuePair<string, XDocument> project in projects) ReadProject(project.Key, project.Value, central, manifest);

            manifest.Packages = manifest.Packages.GroupBy(p => p.Ecosystem + "|" + PackageNames.KeyOf(p.Ecosystem, p.Name) + "|" + p.ManifestPath).Select(g => g.First()).ToList();

            // One manifest may name a package twice, for two frameworks. A row for each would break the key and say nothing new.
            manifest.Dependencies = manifest.Dependencies.GroupBy(d => d.Ecosystem + "|" + PackageNames.KeyOf(d.Ecosystem, d.PackageName) + "|" + d.ManifestPath)
                .Select(g => g.FirstOrDefault(d => d.VersionSpec != null) ?? g.First()).ToList();
            return manifest;
        }

        private static bool IsMsBuild(string name)
        {
            return name.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".fsproj", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".vbproj", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Directory.Packages.props", StringComparison.OrdinalIgnoreCase) || name.Equals("Directory.Build.props", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsDockerfile(string name)
        {
            return name.Equals("Dockerfile", StringComparison.OrdinalIgnoreCase) || name.Equals("Containerfile", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("Dockerfile.", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".Dockerfile", StringComparison.OrdinalIgnoreCase);
        }

        private static XDocument ReadXml(string text)
        {
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxFileLength };
            using (StringReader source = new StringReader(text.TrimStart('\uFEFF')))
            using (XmlReader reader = XmlReader.Create(source, settings))
            {
                return XDocument.Load(reader);
            }
        }

        private static string Folder(string path)
        {
            int slash = path.LastIndexOf('/');
            return slash < 0 ? "" : path.Substring(0, slash);
        }

        private static Dictionary<string, string> CentralVersions(XDocument document)
        {
            Dictionary<string, string> versions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (XElement element in document.Descendants().Where(e => e.Name.LocalName == "PackageVersion"))
            {
                string? name = Value(element, "Include") ?? Value(element, "Update");
                string? version = Value(element, "Version");
                if (name != null && version != null) versions[name] = version;
            }

            return versions;
        }

        private static string? Value(XElement element, string name)
        {
            string? value = element.Attributes().FirstOrDefault(a => a.Name.LocalName == name)?.Value ?? element.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value;
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string? Property(XDocument document, string name)
        {
            string? value = document.Root?.Elements().Where(e => e.Name.LocalName == "PropertyGroup").SelectMany(g => g.Elements()).LastOrDefault(e => e.Name.LocalName == name)?.Value;
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static void ReadProject(string path, XDocument document, Dictionary<string, Dictionary<string, string>> central, PackageManifest manifest)
        {
            string fileName = path.Substring(path.LastIndexOf('/') + 1);
            bool project = !fileName.EndsWith(".props", StringComparison.OrdinalIgnoreCase);
            if (project)
            {
                string stem = fileName.Substring(0, fileName.LastIndexOf('.'));
                string? packable = Property(document, "IsPackable");
                bool published = String.Equals(packable, "true", StringComparison.OrdinalIgnoreCase) || String.Equals(Property(document, "GeneratePackageOnBuild"), "true", StringComparison.OrdinalIgnoreCase)
                    || Property(document, "PackageId") != null;
                string name = (Property(document, "PackageId") ?? Property(document, "AssemblyName") ?? stem)
                    .Replace("$(AssemblyName)", Property(document, "AssemblyName") ?? stem, StringComparison.OrdinalIgnoreCase).Replace("$(MSBuildProjectName)", stem, StringComparison.OrdinalIgnoreCase);

                // A name that needs MSBuild to work out is not guessed.
                if (published && !String.Equals(packable, "false", StringComparison.OrdinalIgnoreCase) && !name.Contains("$("))
                    AddPackage(manifest, PackageEcosystemEnum.NuGet, name, Property(document, "PackageVersion") ?? Property(document, "Version"), path);
            }

            foreach (XElement element in document.Descendants().Where(e => e.Name.LocalName == "PackageReference" || e.Name.LocalName == "GlobalPackageReference"))
            {
                string? names = Value(element, "Include") ?? Value(element, "Update");
                if (names == null) continue;
                foreach (string name in names.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (name.Contains("$(")) continue;
                    AddDependency(manifest, PackageEcosystemEnum.NuGet, name, Value(element, "VersionOverride") ?? Value(element, "Version") ?? CentralVersion(central, path, name), path);
                }
            }
        }

        private static string? CentralVersion(Dictionary<string, Dictionary<string, string>> central, string path, string name)
        {
            // MSBuild uses the nearest file above the project and no other.
            for (string folder = Folder(path); ; folder = Folder(folder))
            {
                if (central.TryGetValue(folder, out Dictionary<string, string>? versions)) return versions.TryGetValue(name, out string? version) ? version : null;
                if (folder.Length == 0) return null;
            }
        }

        private static void ReadNpm(ManifestFile file, PackageManifest manifest)
        {
            NpmManifest? npm = JsonSerializer.Deserialize<NpmManifest>(file.Text.TrimStart('\uFEFF'));
            if (npm == null) return;
            if (!String.IsNullOrWhiteSpace(npm.Name) && npm.Private != true && !String.IsNullOrWhiteSpace(npm.Version)) AddPackage(manifest, PackageEcosystemEnum.Npm, npm.Name, npm.Version, file.Path);
            foreach (Dictionary<string, string?>? list in new[] { npm.Dependencies, npm.DevDependencies, npm.PeerDependencies, npm.OptionalDependencies })
            {
                foreach (KeyValuePair<string, string?> entry in list ?? new Dictionary<string, string?>())
                {
                    string spec = (entry.Value ?? "").Trim();

                    // These come from the same checkout and never from a registry.
                    if (spec.StartsWith("file:", StringComparison.Ordinal) || spec.StartsWith("workspace:", StringComparison.Ordinal) || spec.StartsWith("link:", StringComparison.Ordinal) || spec.StartsWith("portal:", StringComparison.Ordinal)) continue;
                    string name = entry.Key;
                    if (spec.StartsWith("npm:", StringComparison.Ordinal))
                    {
                        string alias = spec.Substring(4);
                        int at = alias.LastIndexOf('@');
                        name = at > 0 ? alias.Substring(0, at) : alias;
                        spec = at > 0 ? alias.Substring(at + 1) : "";
                    }

                    AddDependency(manifest, PackageEcosystemEnum.Npm, name, spec, file.Path);
                }
            }
        }

        private static void ReadPythonProject(ManifestFile file, PackageManifest manifest)
        {
            PythonProjectFile project = PythonProjectFile.Parse(file.Text);
            string? name = project.First("project.name") ?? project.First("tool.poetry.name");
            if (name != null) AddPackage(manifest, PackageEcosystemEnum.PyPi, name, project.First("project.version") ?? project.First("tool.poetry.version"), file.Path);
            foreach (KeyValuePair<string, List<string>> entry in project.Values)
            {
                if (entry.Key == "project.dependencies" || entry.Key == "build-system.requires" || entry.Key.StartsWith("project.optional-dependencies.", StringComparison.Ordinal) || entry.Key.StartsWith("dependency-groups.", StringComparison.Ordinal))
                {
                    foreach (string requirement in entry.Value) AddRequirement(manifest, requirement, file.Path);
                }
                else if (entry.Key.StartsWith("tool.poetry.", StringComparison.Ordinal) && entry.Key.Contains("dependencies."))
                {
                    string dependency = entry.Key.Substring(entry.Key.LastIndexOf("dependencies.", StringComparison.Ordinal) + "dependencies.".Length);
                    if (!dependency.Equals("python", StringComparison.OrdinalIgnoreCase) && !dependency.Contains('.')) AddDependency(manifest, PackageEcosystemEnum.PyPi, dependency, entry.Value.FirstOrDefault(), file.Path);
                }
            }
        }

        private static void ReadRequirements(ManifestFile file, PackageManifest manifest)
        {
            foreach (string raw in file.Text.Replace("\\\r\n", " ").Replace("\\\n", " ").Split('\n'))
            {
                int comment = raw.IndexOf('#');
                string line = (comment >= 0 ? raw.Substring(0, comment) : raw).Trim();

                // An option, such as -r or --index-url, names no package.
                if (line.Length > 0 && line[0] != '-') AddRequirement(manifest, line, file.Path);
            }
        }

        private static void AddRequirement(PackageManifest manifest, string requirement, string path)
        {
            string text = requirement.Split(';')[0].Trim();
            int options = text.IndexOf(" --", StringComparison.Ordinal);
            if (options > 0) text = text.Substring(0, options).Trim();
            Match match = _Requirement.Match(text);
            if (!match.Success) return;
            string rest = match.Groups[2].Value.Trim();

            // "name @ url" is a package; a bare URL or a path is not.
            if (rest.Length > 0 && !"=<>!~@(".Contains(rest[0])) return;
            AddDependency(manifest, PackageEcosystemEnum.PyPi, match.Groups[1].Value, rest.Trim('(', ')'), path);
        }

        private static void ReadDockerfile(ManifestFile file, PackageManifest manifest)
        {
            HashSet<string> stages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in file.Text.Replace("\\\r\n", " ").Replace("\\\n", " ").Split('\n'))
            {
                Match match = _From.Match(line);
                if (!match.Success) continue;
                string image = match.Groups[1].Value;
                bool stage = stages.Contains(image);
                if (match.Groups[2].Success) stages.Add(match.Groups[2].Value);
                if (stage || image.Equals("scratch", StringComparison.OrdinalIgnoreCase) || PackageNames.WithoutTag(image).Contains('$')) continue;
                AddDependency(manifest, PackageEcosystemEnum.ContainerImage, PackageNames.WithoutTag(image), PackageNames.TagOf(image), file.Path);
            }
        }

        private static void ReadCompose(ManifestFile file, PackageManifest manifest)
        {
            IDeserializer reader = new DeserializerBuilder().WithNamingConvention(LowerCaseNamingConvention.Instance).IgnoreUnmatchedProperties().Build();
            ComposeFile? compose = reader.Deserialize<ComposeFile?>(new MergingParser(new Parser(new StringReader(file.Text))));
            foreach (ComposeService? service in compose?.Services?.Values ?? Enumerable.Empty<ComposeService?>())
            {
                if (String.IsNullOrWhiteSpace(service?.Image) || PackageNames.WithoutTag(service.Image).Contains('$')) continue;
                string name = PackageNames.WithoutTag(service.Image.Trim());
                string? tag = PackageNames.TagOf(service.Image.Trim());
                if (service.Build != null) AddPackage(manifest, PackageEcosystemEnum.ContainerImage, name, tag != null && tag.Contains('$') ? null : tag, file.Path);
                else AddDependency(manifest, PackageEcosystemEnum.ContainerImage, name, tag, file.Path);
            }
        }

        private static void AddPackage(PackageManifest manifest, PackageEcosystemEnum ecosystem, string name, string? version, string path)
        {
            if (_SafeName.IsMatch(name.Trim())) manifest.Packages.Add(new FleetPackage { Ecosystem = ecosystem, Name = name.Trim(), Version = Spec(version), ManifestPath = path });
        }

        private static void AddDependency(PackageManifest manifest, PackageEcosystemEnum ecosystem, string name, string? spec, string path)
        {
            if (_SafeName.IsMatch(name.Trim())) manifest.Dependencies.Add(new FleetDependency { Ecosystem = ecosystem, PackageName = name.Trim(), VersionSpec = Spec(spec), ManifestPath = path });
        }

        private static string? Spec(string? value)
        {
            return value != null && _SafeSpec.IsMatch(value.Trim()) && value.Trim().Length > 0 ? value.Trim() : null;
        }
    }
}

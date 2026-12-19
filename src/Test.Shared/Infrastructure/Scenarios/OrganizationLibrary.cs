namespace Test.Shared.Infrastructure.Scenarios
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Models;
    using Armada.Core.Services.Organization;
    using Test.Shared.Infrastructure.ApiSurface;

    /// <summary>
    /// The reference organizations under examples/organizations: one directory each, with manifest.yaml, README.md and scenario.json.
    /// </summary>
    public static class OrganizationLibrary
    {
        // A misspelled field must fail, not be dropped.
        private static readonly JsonSerializerOptions _Strict = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            ReadCommentHandling = JsonCommentHandling.Skip,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Folder of the library.
        /// </summary>
        public static string Root => Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "examples", "organizations");

        /// <summary>
        /// Names of the organizations, sorted.
        /// </summary>
        /// <returns>Directory names.</returns>
        public static List<string> Names()
        {
            return Directory.GetDirectories(Root).Where(d => File.Exists(Path.Combine(d, "scenario.json"))).Select(d => Path.GetFileName(d)!).OrderBy(n => n, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Read a file of an organization.
        /// </summary>
        /// <param name="name">Organization.</param>
        /// <param name="file">File name.</param>
        /// <returns>The text, with line feeds.</returns>
        public static string Text(string name, string file)
        {
            return File.ReadAllText(Path.Combine(Root, name, file)).Replace("\r\n", "\n");
        }

        /// <summary>
        /// Read every file below a folder of an organization.
        /// </summary>
        /// <param name="name">Organization.</param>
        /// <param name="folder">Folder below the organization's, with forward slashes.</param>
        /// <returns>Text by path below the folder, with forward slashes.</returns>
        public static Dictionary<string, string> Files(string name, string folder)
        {
            string from = Path.Combine(Root, name, folder.Replace('/', Path.DirectorySeparatorChar));
            return Directory.GetFiles(from, "*", SearchOption.AllDirectories)
                .ToDictionary(f => Path.GetRelativePath(from, f).Replace('\\', '/'), f => File.ReadAllText(f).Replace("\r\n", "\n"), StringComparer.Ordinal);
        }

        /// <summary>
        /// Read the manifest of an organization.
        /// </summary>
        /// <param name="name">Organization.</param>
        /// <returns>The document, with its errors.</returns>
        public static ManifestDocument Manifest(string name)
        {
            return ManifestYamlReader.Read(Text(name, "manifest.yaml"));
        }

        /// <summary>
        /// Read the scenario of an organization.
        /// </summary>
        /// <param name="name">Organization.</param>
        /// <returns>The scenario.</returns>
        public static OrganizationScenario Scenario(string name)
        {
            return JsonSerializer.Deserialize<OrganizationScenario>(Text(name, "scenario.json"), _Strict)!;
        }
    }
}

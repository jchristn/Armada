namespace Armada.Core.Services.Organization
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using Armada.Core.Models;

    /// <summary>
    /// The reference organizations that ship with Armada: the manifests under examples/organizations, read from this assembly.
    /// </summary>
    internal static class ReferenceOrganizations
    {
        private const string _Prefix = "Armada.Core.Organizations/";

        /// <summary>
        /// The executive at the top of one of them.
        /// </summary>
        /// <param name="name">Organization, by its directory.</param>
        /// <returns>Its entry in the manifest.</returns>
        /// <exception cref="InvalidOperationException">Thrown when there is no such organization, or its manifest cannot be read.</exception>
        internal static ManifestEmployee Executive(string name)
        {
            Assembly assembly = typeof(ReferenceOrganizations).Assembly;
            string? resource = assembly.GetManifestResourceNames().FirstOrDefault(r => String.Equals(r.Replace('\\', '/'), _Prefix + name + "/manifest.yaml", StringComparison.Ordinal));
            if (resource == null) throw new InvalidOperationException("This build holds no organization " + name + ".");
            using Stream stream = assembly.GetManifestResourceStream(resource)!;
            using StreamReader reader = new StreamReader(stream);
            ManifestDocument document = ManifestYamlReader.Read(reader.ReadToEnd());
            if (!document.Valid) throw new InvalidOperationException("The manifest of " + name + " is not valid: " + String.Join(" ", document.Errors.Select(e => e.Message)));
            return document.Manifest!.Employees.First(e => e.Executive);
        }
    }
}

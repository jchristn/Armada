namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Helm.Commands;

    /// <summary>
    /// Writes command line options to a registry, and finds a registry by its name or id.
    /// </summary>
    internal static class RegistryFields
    {
        internal static void Apply(PackageRegistry registry, RegistryFieldSettings settings, Vessel? vessel)
        {
            registry.SecretId = settings.SecretId ?? registry.SecretId;
            registry.PublishUrl = settings.PublishUrl ?? registry.PublishUrl;
            registry.KeyReach = settings.KeyReach ?? registry.KeyReach;
            registry.KeyPageUrl = settings.KeyPage ?? registry.KeyPageUrl;
            registry.Brokered = settings.Brokered ?? registry.Brokered;
            if (settings.Expires != null)
                registry.KeyExpiresUtc = DateTime.TryParse(settings.Expires, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal | DateTimeStyles.AdjustToUniversal, out DateTime expires) ? expires : throw new ArgumentException("--expires takes a date, such as 2027-03-31.");
            if (vessel == null != String.IsNullOrWhiteSpace(settings.Package)) throw new ArgumentException("--vessel and --package go together.");
            if (vessel == null) return;
            RegistryPackage? package = registry.Packages.FirstOrDefault(item => item.VesselId == vessel.Id && item.Package == settings.Package);
            if (package == null)
            {
                package = new RegistryPackage { VesselId = vessel.Id, Package = settings.Package!.Trim() };
                registry.Packages.Add(package);
            }

            package.ArtifactPattern = settings.Artifact ?? package.ArtifactPattern;
        }

        internal static PackageRegistry Find(IReadOnlyCollection<PackageRegistry> registries, string nameOrId)
        {
            string wanted = nameOrId.Trim();
            return registries.FirstOrDefault(registry => registry.Id == wanted)
                ?? registries.FirstOrDefault(registry => String.Equals(registry.Name, wanted, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException("No registry is named " + wanted + ". See armada registry list.");
        }
    }
}

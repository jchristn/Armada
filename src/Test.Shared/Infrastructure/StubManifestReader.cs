namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Settings;

    /// <summary>
    /// Manifests by vessel id, held in memory. A vessel that has none cannot be read.
    /// </summary>
    public sealed class StubManifestReader : VesselManifestReader
    {
        /// <summary>
        /// The manifests of each vessel.
        /// </summary>
        public Dictionary<string, List<ManifestFile>> Files { get; } = new Dictionary<string, List<ManifestFile>>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        public StubManifestReader() : base(new ArmadaSettings(), null)
        {
        }

        /// <summary>
        /// Give a vessel one project that publishes a package and uses others.
        /// </summary>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="publishes">Package it publishes, or null.</param>
        /// <param name="uses">Packages it uses.</param>
        public void Project(string vesselId, string? publishes, params string[] uses)
        {
            string text = "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>" + (publishes == null ? "" : "<PackageId>" + publishes + "</PackageId><Version>1.0.0</Version>") + "</PropertyGroup><ItemGroup>"
                + String.Join("", uses.Select(u => "<PackageReference Include=\"" + u + "\" Version=\"1.0.0\" />")) + "</ItemGroup></Project>";
            lock (Files) Files[vesselId] = new List<ManifestFile> { new ManifestFile("src/App.csproj", text) };
        }

        /// <inheritdoc />
        public override Task<List<ManifestFile>> ReadAsync(Vessel vessel, CancellationToken token = default)
        {
            lock (Files)
            {
                if (!Files.TryGetValue(vessel.Id, out List<ManifestFile>? files)) throw new InvalidOperationException("No repository with a commit was found.");
                return Task.FromResult(files);
            }
        }
    }
}

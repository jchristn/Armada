namespace Test.Shared.Infrastructure
{
    using System;
    using System.IO;
    using System.Text;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// The translation catalog as it stands in the repository.
    /// </summary>
    public static class CatalogFiles
    {
        /// <summary>
        /// The folder with <c>index.json</c> and one file per language.
        /// </summary>
        public static string Folder => Path.Combine(DashboardSource.RepoRoot(), "src", "Armada.Core", "Resources", "i18n");

        /// <summary>
        /// Open a catalog file.
        /// </summary>
        /// <param name="name">File name, such as <c>de.json</c>.</param>
        /// <returns>The stream, or null when there is no such file.</returns>
        public static Stream? Open(string name)
        {
            string path = Path.Combine(Folder, name);
            return File.Exists(path) ? File.OpenRead(path) : null;
        }

        /// <summary>
        /// The whole catalog as one JSON text.
        /// </summary>
        /// <returns>JSON.</returns>
        /// <exception cref="FileNotFoundException">Thrown when the index is missing.</exception>
        public static string Text()
        {
            return Encoding.UTF8.GetString(CombinedCatalog.Build(Open) ?? throw new FileNotFoundException("index.json", Folder));
        }

        /// <summary>
        /// The whole catalog.
        /// </summary>
        /// <returns>Catalog with every language.</returns>
        /// <exception cref="InvalidOperationException">Thrown when it is empty.</exception>
        public static I18nCatalog Load()
        {
            return ArmadaJson.Deserialize<I18nCatalog>(Text()) ?? throw new InvalidOperationException("The catalog is empty.");
        }
    }
}

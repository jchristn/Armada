namespace Armada.Server
{
    using System;
    using System.IO;
    using System.Text.Json;
    using Armada.Core.Services.Localization;
    using SyslogLogging;

    /// <summary>
    /// The translations of the server's own sentences, read from the catalog the Admiral embeds for its clients. Read on
    /// first use, because most Admirals never send a push.
    /// </summary>
    internal static class ServerCatalogResource
    {
        private const string _Resource = "Armada.Server.DashboardShared.i18n.armada.json";

        internal static Lazy<ServerMessageCatalog?> Load(LoggingModule logging)
        {
            return new Lazy<ServerMessageCatalog?>(() =>
            {
                try
                {
                    using Stream? stream = typeof(ServerCatalogResource).Assembly.GetManifestResourceStream(_Resource);
                    return stream == null ? null : new ServerMessageCatalog(stream);
                }
                catch (JsonException ex)
                {
                    logging.Warn("[ServerCatalogResource] could not read the catalog, pushes stay in English: " + ex.Message);
                    return null;
                }
            });
        }
    }
}

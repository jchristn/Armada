namespace Test.Shared.Infrastructure
{
    using System;
    using System.IO;
    using System.Text;
    using System.Text.Encodings.Web;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Models;

    /// <summary>
    /// An Admiral for tools outside this solution: the OpenAPI document it serves (what sdk/python is generated from), and a
    /// running server that the tests of sdk/python call. It has a temporary data directory, free ports and stub agents,
    /// and never reads ~/.armada.
    /// </summary>
    public static class ThrowawayAdmiral
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _Indented = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Write the OpenAPI document of a fresh Admiral to a file.
        /// </summary>
        /// <param name="path">File to write.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="path"/> is null or empty.</exception>
        public static async Task WriteOpenApiDocumentAsync(string path, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(path);
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(new object()).ConfigureAwait(false);
            JsonNode document = JsonNode.Parse(fixture.Server.OpenApiEndpoint.Document)!;
            string json = document.ToJsonString(_Indented).Replace("\r\n", "\n", StringComparison.Ordinal) + "\n";
            await File.WriteAllTextAsync(path, json, new UTF8Encoding(false), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Start an Admiral with one vessel backed by a local repository, write how to reach it to a file, and keep it
        /// running until the input ends or sends a line.
        /// </summary>
        /// <param name="path">File to write <see cref="ThrowawayAdmiralInfo"/> to. It appears complete or not at all.</param>
        /// <param name="input">Input to wait on, normally the console's. The caller closes it to stop the server.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="path"/> is null or empty.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="input"/> is null.</exception>
        public static async Task ServeAsync(string path, TextReader input, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(path);
            ArgumentNullException.ThrowIfNull(input);
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(new object()).ConfigureAwait(false);
            ThrowawayAdmiralInfo info = new ThrowawayAdmiralInfo { BaseUrl = fixture.BaseUrl, AdminToken = fixture.AdminToken };
            using (ArmadaClient admin = LiveServerSetup.Admin(fixture))
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admin, "sdk").ConfigureAwait(false);
                info.VesselId = setup.Vessel.Id;
                info.RepositoryPath = setup.BarePath;
            }

            string partial = path + ".partial";
            await File.WriteAllTextAsync(partial, JsonSerializer.Serialize(info, _Indented), new UTF8Encoding(false), token).ConfigureAwait(false);
            File.Move(partial, path, true);
            await input.ReadLineAsync(token).ConfigureAwait(false);
        }

        #endregion
    }
}

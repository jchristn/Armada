namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Seeds the organization and then six weeks of its life.
    /// </summary>
    public sealed class OrganizationStorySeeder
    {
        private readonly DatabaseDriver _Db;
        private readonly string _DatabasePath;
        private readonly ArmadaSettings _Settings;
        private readonly SecretProtector _Protector;
        private readonly LoggingModule _Logging;
        private readonly DemoPeople _People;
        private readonly DemoSeedOptions _Options;

        /// <summary>
        /// Create the seeder.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <param name="databasePath">Its file.</param>
        /// <param name="settings">Settings of the Admiral.</param>
        /// <param name="protector">Encrypts the made-up secrets with the key of this data directory.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="people">People.</param>
        /// <param name="options">Options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public OrganizationStorySeeder(DatabaseDriver db, string databasePath, ArmadaSettings settings, SecretProtector protector, LoggingModule logging, DemoPeople people, DemoSeedOptions options)
        {
            _Db = db ?? throw new ArgumentNullException(nameof(db));
            _DatabasePath = databasePath ?? throw new ArgumentNullException(nameof(databasePath));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Protector = protector ?? throw new ArgumentNullException(nameof(protector));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _People = people ?? throw new ArgumentNullException(nameof(people));
            _Options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>
        /// Seed.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task SeedAsync()
        {
            DateTime now = DateTime.UtcNow;
            await new OrganizationSeeder(_Db, _Settings, _Logging, _People, _Options.Captains, _Options.DataDirectory, now.AddDays(-DemoStory.Days)).SeedAsync().ConfigureAwait(false);
        }
    }
}

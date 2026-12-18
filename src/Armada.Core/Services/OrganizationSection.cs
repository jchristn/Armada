namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// The part of an executive's or a manager's prompt that says what it is responsible for, written from its stored desk
    /// (AG-5.4): its team, the objectives it owns, the work its lineages have under way, the proposals and escalations that wait,
    /// anything frozen, its last wakes, the reports from below and its last brief. Work a person started privately is named with
    /// who asked for it; nothing anyone wrote in a conversation is in it.
    /// </summary>
    public static class OrganizationSection
    {
        #region Public-Members

        /// <summary>
        /// Heading of the section.
        /// </summary>
        public const string Heading = "## Your organization";

        /// <summary>
        /// Most entries each list shows.
        /// </summary>
        public const int MaxEntries = Desk.MaxEntries;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Write the section of an executive from its desk.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="executive">The executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The section.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static Task<string> BuildAsync(DatabaseDriver database, Employee executive, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            return BuildAsync(new DeskService(database), executive, token);
        }

        /// <summary>
        /// Write the section of an executive or a manager from its desk.
        /// </summary>
        /// <param name="desks">Desk service.</param>
        /// <param name="employee">The employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The section.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<string> BuildAsync(DeskService desks, Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(desks);
            ArgumentNullException.ThrowIfNull(employee);
            Desk desk = await desks.ReadAsync(employee, token).ConfigureAwait(false);
            return DeskText.Render(desk, Heading);
        }

        #endregion
    }
}

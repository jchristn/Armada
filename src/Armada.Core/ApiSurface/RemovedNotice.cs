namespace Armada.Core.ApiSurface
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What a removed name answers with, the same on every surface: that it is gone, what replaced it, the release that
    /// removed it and where the upgrade guide is. REST and WebSocket carry it as <c>Data</c>.
    /// </summary>
    public class RemovedNotice
    {
        #region Public-Members

        /// <summary>
        /// The code of every removal notice.
        /// </summary>
        public const string RemovedCode = "Removed";

        /// <summary>
        /// Always <see cref="RemovedCode"/>.
        /// </summary>
        public string Code { get; set; } = RemovedCode;

        /// <summary>
        /// The surface the name belonged to.
        /// </summary>
        public RetiredSurfaceKindEnum Kind { get; set; } = RetiredSurfaceKindEnum.Route;

        /// <summary>
        /// The removed name.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// What to use instead.
        /// </summary>
        public string Replacement { get; set; } = String.Empty;

        /// <summary>
        /// Release that removed it.
        /// </summary>
        public string RemovedIn { get; set; } = String.Empty;

        /// <summary>
        /// Link to the upgrade guide.
        /// </summary>
        public string Link { get; set; } = RetiredSurface.UpgradeGuideUrl;

        #endregion

        #region Private-Members

        private const string _NothingPrefix = "nothing: ";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the notice for an entry.
        /// </summary>
        /// <param name="entry">Entry of the removal list.</param>
        /// <returns>Notice.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public static RemovedNotice FromEntry(RetiredSurfaceEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            return new RemovedNotice { Kind = entry.Kind, Name = entry.Name, Replacement = entry.Replacement, RemovedIn = entry.RetiredIn };
        }

        /// <summary>
        /// The notice as one sentence for a person.
        /// </summary>
        /// <returns>Message.</returns>
        public string ToMessage()
        {
            string what = Kind == RetiredSurfaceKindEnum.CliCommand ? "armada " + Name : Name;
            string instead = Replacement.StartsWith(_NothingPrefix, StringComparison.Ordinal)
                ? "Nothing replaces it: " + Replacement.Substring(_NothingPrefix.Length) + "."
                : "Use " + Replacement + " instead.";
            string message = what + " was removed in " + RemovedIn + ". " + instead + " See " + Link + ".";
            // A route, a command or a field is sent by a program. A client built for an older Admiral shows this text to a person
            // who cannot change the call, so it also says what that person can do.
            bool calledByProgram = Kind == RetiredSurfaceKindEnum.Route || Kind == RetiredSurfaceKindEnum.WebSocketCommand || Kind == RetiredSurfaceKindEnum.Field;
            return calledByProgram ? message + " If an Armada app showed you this, update the app to " + Constants.ProductVersion + "." : message;
        }

        #endregion
    }
}

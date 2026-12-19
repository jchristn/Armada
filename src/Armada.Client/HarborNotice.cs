namespace Armada.Client
{
    using System;

    /// <summary>
    /// A desktop notification the Harbor app shows for what waits for its person.
    /// </summary>
    public sealed class HarborNotice
    {
        /// <summary>The first line.</summary>
        public string Title { get; set; } = String.Empty;

        /// <summary>The text under it.</summary>
        public string Body { get; set; } = String.Empty;

        /// <summary>The dashboard page it opens, a path below the dashboard's address.</summary>
        public string Href { get; set; } = String.Empty;
    }
}

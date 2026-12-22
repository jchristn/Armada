namespace Armada.Proxy.Services
{
    using System;
    using System.Text;

    /// <summary>
    /// Marks the dashboard's index page as served by the proxy. Only here is there a proxy session to ask about, so the
    /// dashboard asks for its context only when it finds the mark, and an Admiral that serves the dashboard itself is not
    /// asked for a route it does not have.
    /// </summary>
    public static class DashboardIndexMark
    {
        /// <summary>
        /// The element the dashboard looks for.
        /// </summary>
        public const string Meta = "<meta name=\"armada-proxy\" content=\"1\">";

        /// <summary>
        /// The page with the mark at the start of its head, or at its start when it has no head.
        /// </summary>
        /// <param name="html">The index page.</param>
        /// <returns>The marked page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when html is null.</exception>
        public static byte[] Mark(byte[] html)
        {
            ArgumentNullException.ThrowIfNull(html);
            string text = Encoding.UTF8.GetString(html);
            if (text.Contains(Meta, StringComparison.Ordinal)) return html;
            int head = text.IndexOf("<head", StringComparison.OrdinalIgnoreCase);
            int end = head < 0 ? -1 : text.IndexOf('>', head);
            string marked = end < 0 ? Meta + text : text.Substring(0, end + 1) + Meta + text.Substring(end + 1);
            return Encoding.UTF8.GetBytes(marked);
        }
    }
}

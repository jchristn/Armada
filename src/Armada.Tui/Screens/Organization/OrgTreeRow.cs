namespace Armada.Tui.Screens.Organization
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// One visible line of the organization tree.
    /// </summary>
    public class OrgTreeRow
    {
        /// <summary>
        /// The employee with its reports.
        /// </summary>
        public OrganizationTreeNode Node { get; }

        /// <summary>
        /// How far the line is indented; 0 for a root.
        /// </summary>
        public int Depth { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="node">The employee with its reports.</param>
        /// <param name="depth">Indentation.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="node"/> is null.</exception>
        public OrgTreeRow(OrganizationTreeNode node, int depth)
        {
            Node = node ?? throw new ArgumentNullException(nameof(node));
            Depth = depth;
        }
    }
}

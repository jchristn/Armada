namespace Armada.Server.Ask
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// A playbook chosen for a conversation on a vessel, with how it was chosen.
    /// </summary>
    public sealed class ReadingDockPlaybook
    {
        /// <summary>
        /// The playbook.
        /// </summary>
        public Playbook Playbook { get; }

        /// <summary>
        /// The selection that named it.
        /// </summary>
        public SelectedPlaybook Selection { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="playbook">Playbook.</param>
        /// <param name="selection">Selection.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ReadingDockPlaybook(Playbook playbook, SelectedPlaybook selection)
        {
            Playbook = playbook ?? throw new ArgumentNullException(nameof(playbook));
            Selection = selection ?? throw new ArgumentNullException(nameof(selection));
        }
    }
}

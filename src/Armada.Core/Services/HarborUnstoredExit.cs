namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Harbor;

    /// <summary>
    /// The exit of a Harbor job that the database refused, kept in memory until it is stored because the Harbor's link does not
    /// confirm results and so cannot send it again.
    /// </summary>
    internal class HarborUnstoredExit
    {
        /// <summary>Harbor that reported the exit.</summary>
        internal string HarborId { get; }

        /// <summary>The exit message.</summary>
        internal HarborExited Exited { get; }

        /// <summary>Whether the Harbor is known to own the job. False when the database refused that question too.</summary>
        internal bool OwnerChecked { get; }

        /// <summary>Instantiate.</summary>
        /// <param name="harborId">Harbor that reported the exit.</param>
        /// <param name="exited">The exit message.</param>
        /// <param name="ownerChecked">Whether the Harbor is known to own the job.</param>
        /// <exception cref="ArgumentNullException">Thrown when the Harbor or the message is null.</exception>
        internal HarborUnstoredExit(string harborId, HarborExited exited, bool ownerChecked)
        {
            HarborId = harborId ?? throw new ArgumentNullException(nameof(harborId));
            Exited = exited ?? throw new ArgumentNullException(nameof(exited));
            OwnerChecked = ownerChecked;
        }
    }
}

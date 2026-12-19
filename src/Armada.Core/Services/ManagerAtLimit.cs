namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// A manager that has as many direct reports as the span guard allows.
    /// </summary>
    internal sealed class ManagerAtLimit
    {
        internal Employee Manager { get; }

        internal int Reports { get; }

        internal int Limit { get; }

        internal ManagerAtLimit(Employee manager, int reports, int limit)
        {
            Manager = manager ?? throw new ArgumentNullException(nameof(manager));
            Reports = reports;
            Limit = limit;
        }
    }
}

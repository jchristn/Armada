namespace Armada.Core.Services.Insights
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// A table that a view offers, built only when it is asked for.
    /// </summary>
    internal sealed class InsightTableSpec
    {
        internal string Id { get; }

        internal string Title { get; }

        internal Func<InsightTable, Task> Fill { get; }

        internal InsightTableSpec(string id, string title, Func<InsightTable, Task> fill)
        {
            Id = id;
            Title = title;
            Fill = fill;
        }
    }
}

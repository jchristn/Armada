namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// One list under test in Database.ContinuationPaging: how to add a row at a time, and how to read a page.
    /// </summary>
    public sealed class GrowingList
    {
        /// <summary>
        /// List name, used as the case id.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Adds a row with the given sort time and returns its id.
        /// </summary>
        public Func<DateTime, Task<string>> AddAsync { get; }

        /// <summary>
        /// Reads a page: most results, rows to skip, continuation token.
        /// </summary>
        public Func<int?, int?, string?, Task<GrowingListPage>> ReadAsync { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="name">List name.</param>
        /// <param name="add">Adds a row.</param>
        /// <param name="read">Reads a page.</param>
        public GrowingList(string name, Func<DateTime, Task<string>> add, Func<int?, int?, string?, Task<GrowingListPage>> read)
        {
            Name = name;
            AddAsync = add;
            ReadAsync = read;
        }
    }
}

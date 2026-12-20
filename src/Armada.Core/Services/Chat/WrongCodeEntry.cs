namespace Armada.Core.Services.Chat
{
    using System;

    /// <summary>
    /// One account's wrong link codes, as the eviction of <see cref="ChatPeopleService"/> weighs it.
    /// </summary>
    internal sealed class WrongCodeEntry
    {
        /// <summary>
        /// The connection and account.
        /// </summary>
        internal string Key { get; }

        /// <summary>
        /// Wrong codes within the code lifetime.
        /// </summary>
        internal int Count { get; }

        /// <summary>
        /// When the last of them came.
        /// </summary>
        internal DateTime Last { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="key">The connection and account.</param>
        /// <param name="count">Wrong codes within the code lifetime.</param>
        /// <param name="last">When the last of them came.</param>
        internal WrongCodeEntry(string key, int count, DateTime last)
        {
            Key = key;
            Count = count;
            Last = last;
        }
    }
}

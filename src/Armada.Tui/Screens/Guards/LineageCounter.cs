namespace Armada.Tui.Screens.Guards
{
    using System;

    /// <summary>
    /// One counter of a piece of work against its limit, such as "Hop 5 of 8". Thread-safe (immutable).
    /// </summary>
    public class LineageCounter
    {
        #region Public-Members

        /// <summary>
        /// Translated text.
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// How much is used.
        /// </summary>
        public long Used { get; }

        /// <summary>
        /// The limit.
        /// </summary>
        public long Limit { get; }

        /// <summary>
        /// True when the limit is reached.
        /// </summary>
        public bool Reached
        {
            get { return Used >= Limit; }
        }

        /// <summary>
        /// True from three quarters of the limit.
        /// </summary>
        public bool Near
        {
            get { return Used * 4 >= Limit * 3; }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="text">Translated text.</param>
        /// <param name="used">How much is used.</param>
        /// <param name="limit">The limit.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is null.</exception>
        public LineageCounter(string text, long used, long limit)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Used = used;
            Limit = limit;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The text with a bar of ten cells, so that it is read at a glance.
        /// </summary>
        /// <returns>Text and bar.</returns>
        public string WithBar()
        {
            int filled = Limit < 1 ? 10 : (int)Math.Clamp(Used * 10 / Limit, Used > 0 ? 1 : 0, 10);
            return "[" + new string('#', filled) + new string('.', 10 - filled) + "] " + Text;
        }

        #endregion
    }
}

namespace Armada.Core.ApiSurface
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One public name on the removal list (<see cref="RetiredSurface"/>). Immutable and safe to share between threads.
    /// </summary>
    public class RetiredSurfaceEntry
    {
        #region Public-Members

        /// <summary>
        /// The surface the name belongs to.
        /// </summary>
        public RetiredSurfaceKindEnum Kind { get; }

        /// <summary>
        /// The removed name, in the form <see cref="RetiredSurfaceKindEnum"/> gives for its kind.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// What to use instead. For a route it starts with the replacement's "METHOD template".
        /// </summary>
        public string Replacement { get; }

        /// <summary>
        /// Release that removes the name, for example 2.0.0.
        /// </summary>
        public string RetiredIn { get; }

        /// <summary>
        /// The plan item or deprecation id that removes it, for example AG-1.5.
        /// </summary>
        public string Item { get; }

        /// <summary>
        /// True once the name is gone from the product and answers with a removal notice. False while the item that
        /// removes it is still to come: the name is listed with its replacement and still works.
        /// </summary>
        public bool InEffect { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="kind">Surface kind.</param>
        /// <param name="name">Removed name.</param>
        /// <param name="replacement">Replacement.</param>
        /// <param name="retiredIn">Release that removes it.</param>
        /// <param name="item">Plan item or deprecation id.</param>
        /// <param name="inEffect">Whether the name is already gone.</param>
        /// <exception cref="ArgumentNullException">A text argument is null or empty.</exception>
        public RetiredSurfaceEntry(RetiredSurfaceKindEnum kind, string name, string replacement, string retiredIn, string item, bool inEffect)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (String.IsNullOrEmpty(replacement)) throw new ArgumentNullException(nameof(replacement));
            if (String.IsNullOrEmpty(retiredIn)) throw new ArgumentNullException(nameof(retiredIn));
            if (String.IsNullOrEmpty(item)) throw new ArgumentNullException(nameof(item));
            Kind = kind;
            Name = name;
            Replacement = replacement;
            RetiredIn = retiredIn;
            Item = item;
            InEffect = inEffect;
        }

        #endregion
    }
}

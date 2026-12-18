namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A directory search (AG-3.9). Every filter that is set must match. A run searches from its own employee; a person
    /// searches every employee they can see, and from an employee when From names one.
    /// </summary>
    public class DirectorySearchRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Holds this duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Has a skill with this name or ID.
        /// </summary>
        public string? Skill { get; set; } = null;

        /// <summary>
        /// Its Agent Card carries this tag.
        /// </summary>
        public string? Tag { get; set; } = null;

        /// <summary>
        /// Words found in the name, handle, title or description.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// The employee to search from, by ID, for a person. A run always searches from its own.
        /// </summary>
        public string? From { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with a page of 25.
        /// </summary>
        public DirectorySearchRequest() : base(25)
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the filters and paging from the query string. A value there overrides the body.
        /// </summary>
        /// <param name="queryGetter">Reads one query value.</param>
        /// <exception cref="ArgumentNullException">Thrown when the getter is null.</exception>
        /// <exception cref="ArgumentException">Thrown when duty is no duty.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("duty");
            if (!String.IsNullOrEmpty(value))
            {
                if (!EnumNames.TryParse(value.Trim(), true, out DutyEnum duty)) throw new ArgumentException("duty must be one of " + String.Join(", ", Enum.GetNames<DutyEnum>()) + ".");
                Duty = duty;
            }

            value = queryGetter("skill");
            if (!String.IsNullOrEmpty(value)) Skill = value;
            value = queryGetter("tag");
            if (!String.IsNullOrEmpty(value)) Tag = value;
            value = queryGetter("text");
            if (!String.IsNullOrEmpty(value)) Text = value;
            value = queryGetter("from");
            if (!String.IsNullOrEmpty(value)) From = value;
        }

        #endregion
    }
}

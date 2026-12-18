namespace Armada.Tui.Screens.Kit
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// How long a permission lasts: until somebody takes it back, or for a number of days. Not thread-safe.
    /// </summary>
    public class UntilField : SelectField<string>
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public UntilField(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            ModalHost = context.Modals;
            PickerTitle = "Until";
            Options = new List<SelectOption<string>>
            {
                new SelectOption<string>("", context.Loc.T("Until you take it back")),
                new SelectOption<string>("1", context.Loc.T("For one day")),
                new SelectOption<string>("7", context.Loc.T("For one week")),
                new SelectOption<string>("30", context.Loc.T("For 30 days"))
            };
            SetValue("");
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// When it ends, or null when it does not end by itself.
        /// </summary>
        /// <returns>UTC time or null.</returns>
        public DateTime? ExpiresUtc()
        {
            return String.IsNullOrEmpty(Value) ? null : _Context.Clock.UtcNow.AddDays(Int32.Parse(Value, CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// The end in words: a date, or until it is taken back.
        /// </summary>
        /// <returns>Text.</returns>
        public string Describe()
        {
            DateTime? expires = ExpiresUtc();
            return expires.HasValue ? _Context.Loc.FormatDateTime(expires.Value) : _Context.Loc.T("Until you take it back");
        }

        #endregion
    }
}

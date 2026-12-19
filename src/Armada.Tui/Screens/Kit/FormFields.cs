namespace Armada.Tui.Screens.Kit
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Adds the pickers of a dialog form with their window, title and value set. Not thread-safe; use on the UI thread.
    /// </summary>
    public class FormFields
    {
        #region Public-Members

        /// <summary>
        /// The form.
        /// </summary>
        public FormView Form { get; } = new FormView { WrapLabels = true };

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public FormFields(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a line of text.
        /// </summary>
        /// <param name="label">English label.</param>
        /// <param name="value">Value.</param>
        /// <param name="hint">English hint, or null.</param>
        /// <param name="placeholder">English placeholder.</param>
        /// <returns>The field.</returns>
        public InputField Line(string label, string? value, string? hint = null, string placeholder = "")
        {
            return Wrapped(Form.AddField(label, new InputField { Value = value ?? "", Placeholder = placeholder }, hint));
        }

        /// <summary>
        /// Add several lines of text.
        /// </summary>
        /// <param name="label">English label.</param>
        /// <param name="value">Value.</param>
        /// <param name="height">Rows.</param>
        /// <param name="hint">English hint, or null.</param>
        /// <returns>The field.</returns>
        public TextAreaField Area(string label, string? value, int height, string? hint = null)
        {
            return Wrapped(Form.AddField(label, new TextAreaField(value ?? "") { ShowFooter = false }, hint, height));
        }

        /// <summary>
        /// Add a yes or no field.
        /// </summary>
        /// <param name="label">English label.</param>
        /// <param name="value">Value.</param>
        /// <param name="caption">English caption.</param>
        /// <returns>The field.</returns>
        public ToggleField Toggle(string label, bool value, string caption = "")
        {
            return Wrapped(Form.AddField(label, new ToggleField(value), caption.Length > 0 ? caption : null));
        }

        /// <summary>
        /// Add a choice of one.
        /// </summary>
        /// <param name="label">English label, the title of the picker too.</param>
        /// <param name="value">Value.</param>
        /// <param name="options">Options, translated.</param>
        /// <param name="hint">English hint, or null.</param>
        /// <returns>The field.</returns>
        public SelectField<string> Choose(string label, string? value, IEnumerable<SelectOption<string>> options, string? hint = null)
        {
            SelectField<string> field = Wrapped(Form.AddField(label, new SelectField<string>(), hint));
            field.ModalHost = _Context.Modals;
            field.PickerTitle = label;
            field.Options = options.ToList();
            field.SetValue(value ?? "");
            return field;
        }

        /// <summary>
        /// Add a choice of any number.
        /// </summary>
        /// <param name="label">English label, the title of the picker too.</param>
        /// <param name="values">Values.</param>
        /// <param name="options">Options, translated.</param>
        /// <param name="hint">English hint, or null.</param>
        /// <returns>The field.</returns>
        public MultiSelectField<string> ChooseMany(string label, IEnumerable<string>? values, IEnumerable<SelectOption<string>> options, string? hint = null)
        {
            MultiSelectField<string> field = Wrapped(Form.AddField(label, new MultiSelectField<string>(), hint));
            field.ModalHost = _Context.Modals;
            field.PickerTitle = label;
            field.Placeholder = "None";
            field.Options = options.ToList();
            field.SetValues(values ?? new List<string>(), false);
            return field;
        }

        /// <summary>
        /// An option whose label and detail are catalog keys.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <param name="label">English label.</param>
        /// <param name="detail">English detail, or empty.</param>
        /// <returns>Translated option.</returns>
        public SelectOption<string> Option(string value, string label, string detail = "")
        {
            return new SelectOption<string>(value, _Context.Loc.T(label), detail.Length > 0 ? _Context.Loc.T(detail) : "");
        }

        /// <summary>
        /// Options for every value of an enum.
        /// </summary>
        /// <typeparam name="T">Enum.</typeparam>
        /// <param name="label">English label of a value.</param>
        /// <param name="detail">English detail of a value, or null.</param>
        /// <returns>Translated options.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="label"/> is null.</exception>
        public List<SelectOption<string>> Options<T>(Func<T, string> label, Func<T, string>? detail = null) where T : struct, Enum
        {
            ArgumentNullException.ThrowIfNull(label);
            return Enum.GetValues<T>().Select(v => Option(v.ToString(), label(v), detail != null ? detail(v) : "")).ToList();
        }

        /// <summary>
        /// Put the cursor in the first field and make the dialog.
        /// </summary>
        /// <param name="title">English title.</param>
        /// <param name="submitLabel">English label of the button.</param>
        /// <param name="intro">Translated text above the fields.</param>
        /// <returns>The dialog; the caller sets what it does and shows it.</returns>
        public FormModal Dialog(string title, string submitLabel, string intro = "")
        {
            Form.MarkClean();
            Form.Scope.FocusFirst();
            return new FormModal(title, Form, _Context, submitLabel) { Intro = intro };
        }

        #endregion

        #region Private-Methods

        // What a field means is said whole, on as many rows as it needs.
        private T Wrapped<T>(T field)
        {
            Form.Rows[Form.Rows.Count - 1].HintRows = 4;
            return field;
        }

        #endregion
    }
}

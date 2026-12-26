namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Services.Localization;
    using Avalonia;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Controls.ApplicationLifetimes;
    using Avalonia.Controls.Primitives;
    using Avalonia.Data;
    using Avalonia.Media;
    using Avalonia.Reactive;

    /// <summary>
    /// The Harbor app's language, over the catalog every client shares (<c>armada.json</c>, embedded) and the same
    /// <see cref="LocalizationService"/> the TUI uses. Text a control shows (a label, a button, a tooltip, a placeholder,
    /// an accessible name, a window title, a tab or menu header) is looked up in the catalog when it is set, as the TUI's
    /// widgets do, so code passes the English text; a sentence with values is written with <see cref="T(string, object?[])"/>.
    /// A control marked <see cref="SetVerbatim"/> shows data (names, paths, output) and is left alone. Choosing another
    /// language re-translates every text on screen at once. Use on the UI thread.
    /// </summary>
    public static class HarborText
    {
        #region Public-Members

        /// <summary>
        /// The active locale code, such as <c>de</c>.
        /// </summary>
        public static string Locale
        {
            get { return _Loc.Locale; }
        }

        /// <summary>
        /// The culture of the active language, for numbers and dates.
        /// </summary>
        public static CultureInfo Culture
        {
            get { return _Loc.Culture; }
        }

        /// <summary>
        /// The localizer, for code that takes an <see cref="ITextLocalizer"/>.
        /// </summary>
        public static ITextLocalizer Localizer
        {
            get { return _Loc; }
        }

        /// <summary>
        /// The shipped languages, in the catalog's order.
        /// </summary>
        public static IReadOnlyList<I18nLocaleMeta> Languages
        {
            get { return _Loc.SupportedLocales; }
        }

        /// <summary>
        /// Raised after the language changed and the text on screen was translated again.
        /// </summary>
        public static event EventHandler? Changed;

        /// <summary>
        /// Marks a control whose text is data (a name, a path, output) and is never translated.
        /// </summary>
        public static readonly AttachedProperty<bool> VerbatimProperty = AvaloniaProperty.RegisterAttached<Control, bool>("Verbatim", typeof(HarborText));

        #endregion

        #region Private-Members

        private const string _Resources = "Armada.Harbor.i18n.";
        private static readonly LocalizationService _Loc = new LocalizationService();
        private static readonly ConditionalWeakTable<AvaloniaObject, Dictionary<AvaloniaProperty, HarborTextSource>> _Sources = new ConditionalWeakTable<AvaloniaObject, Dictionary<AvaloniaProperty, HarborTextSource>>();
        private static readonly HashSet<string> _Phrases = FixedPhrases();
        private static bool _Installed = false;
        private static bool _Writing = false;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Watch the text properties of every control, so text is translated as it is set. Install once, before any window
        /// opens.
        /// </summary>
        public static void Install()
        {
            if (_Installed) return;
            _Installed = true;
            Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) => Turn(window));
            Watch(TextBlock.TextProperty);
            Watch(Avalonia.Controls.Documents.Run.TextProperty);
            Watch(TextBox.PlaceholderTextProperty);
            Watch(AutomationProperties.NameProperty);
            Watch(Window.TitleProperty);
            Watch(NativeMenuItem.HeaderProperty);
            Watch(NativeMenuItem.ToolTipProperty);
            Watch(TrayIcon.ToolTipTextProperty);
            WatchObject(ContentControl.ContentProperty);
            WatchObject(HeaderedContentControl.HeaderProperty);
            WatchObject(ToolTip.TipProperty);
        }

        /// <summary>
        /// Choose the language from a setting and translate the text on screen again.
        /// </summary>
        /// <param name="setting"><see cref="LocaleChoice.Auto"/> for the system's language, or a locale code.</param>
        /// <returns>The locale now active.</returns>
        public static string Apply(string? setting)
        {
            string locale = Resolve(setting);
            if (_Loc.Catalog == null || !_Loc.Catalog.Locales.ContainsKey(locale)) _Loc.SetCatalog(Load(locale));
            if (locale == _Loc.Locale && _Loc.Catalog != null) return locale;
            _Loc.SetLocale(locale);
            CultureInfo.CurrentCulture = _Loc.Culture;
            CultureInfo.CurrentUICulture = _Loc.Culture;
            Retranslate();
            EventHandler? handler = Changed;
            if (handler != null) handler(null, EventArgs.Empty);
            return locale;
        }

        /// <summary>
        /// The locale a setting chooses, without applying it.
        /// </summary>
        /// <param name="setting">Setting.</param>
        /// <returns>Locale code.</returns>
        public static string Resolve(string? setting)
        {
            return LocaleChoice.Resolve(setting, CultureInfo.InstalledUICulture.Name, _Loc);
        }

        /// <summary>
        /// Translate English text (the catalog key).
        /// </summary>
        /// <param name="text">English text.</param>
        /// <returns>The text in the active language, or the English text when the catalog lacks it.</returns>
        public static string T(string text)
        {
            return _Loc.T(text);
        }

        /// <summary>
        /// Translate an English sentence with <c>{{name}}</c> placeholders and fill them. Values are inserted after the
        /// translation, so they are never translated themselves.
        /// </summary>
        /// <param name="text">English text.</param>
        /// <param name="pairs">Placeholder names and values, alternating.</param>
        /// <returns>The sentence in the active language.</returns>
        /// <exception cref="ArgumentException">The pairs are not names and values.</exception>
        public static string T(string text, params object?[] pairs)
        {
            if (pairs == null || pairs.Length % 2 != 0) throw new ArgumentException("Pass names and values in pairs.", nameof(pairs));
            Dictionary<string, object?> args = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (int i = 0; i < pairs.Length; i += 2) args[Convert.ToString(pairs[i], CultureInfo.InvariantCulture) ?? ""] = pairs[i + 1];
            return _Loc.T(text, args);
        }

        /// <summary>
        /// Fill an English sentence with <c>{{name}}</c> placeholders without translating it, for records that stay
        /// English (the Activity log and the log file).
        /// </summary>
        /// <param name="text">English text.</param>
        /// <param name="pairs">Placeholder names and values, alternating.</param>
        /// <returns>The English sentence.</returns>
        /// <exception cref="ArgumentException">The pairs are not names and values.</exception>
        public static string English(string text, params object?[] pairs)
        {
            if (pairs == null || pairs.Length % 2 != 0) throw new ArgumentException("Pass names and values in pairs.", nameof(pairs));
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < pairs.Length; i += 2) values[Convert.ToString(pairs[i], CultureInfo.InvariantCulture) ?? ""] = Convert.ToString(pairs[i + 1], CultureInfo.InvariantCulture) ?? "";
            return ServerMessage.Fill(text, values);
        }

        /// <summary>
        /// Word a message that Core or the client built (<see cref="HarborMessages"/>) in the active language, as
        /// <see cref="ServerWords"/> words a server message: the key is translated and the values are filled after. A value
        /// that is itself a fixed Harbor phrase (such as "No reason was given.") is translated too; pass other worded values
        /// (a delay, feature names) as overrides.
        /// </summary>
        /// <param name="message">Message, or null.</param>
        /// <param name="overrides">Placeholder names and values that replace the message's own, alternating.</param>
        /// <returns>The sentence in the active language, or an empty string for null.</returns>
        /// <exception cref="ArgumentException">The overrides are not names and values.</exception>
        public static string Say(ServerMessage? message, params object?[] overrides)
        {
            if (overrides == null || overrides.Length % 2 != 0) throw new ArgumentException("Pass names and values in pairs.", nameof(overrides));
            if (message == null) return String.Empty;
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in message.Params)
                values[pair.Key] = _Phrases.Contains(pair.Value) ? _Loc.T(pair.Value) : pair.Value;
            for (int i = 0; i < overrides.Length; i += 2)
                values[Convert.ToString(overrides[i], CultureInfo.InvariantCulture) ?? ""] = Convert.ToString(overrides[i + 1], CultureInfo.CurrentCulture) ?? "";
            return ServerWords.Say(_Loc, message.Key, values, message.Text);
        }

        /// <summary>
        /// A number in the active language.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <returns>Formatted number.</returns>
        public static string Number(long value)
        {
            return _Loc.FormatNumber(value);
        }

        /// <summary>
        /// A local date and time in the active language.
        /// </summary>
        /// <param name="utc">UTC time.</param>
        /// <returns>Formatted date and time.</returns>
        public static string DateTimeText(DateTime utc)
        {
            return _Loc.FormatDateTime(utc);
        }

        /// <summary>
        /// The time since a past moment, such as "5m ago", in the active language.
        /// </summary>
        /// <param name="utc">UTC time.</param>
        /// <returns>Relative time.</returns>
        public static string Ago(DateTime utc)
        {
            return _Loc.FormatRelative(utc, DateTime.UtcNow);
        }

        /// <summary>
        /// Mark a control whose text is data, so it is never translated.
        /// </summary>
        /// <param name="control">Control.</param>
        /// <param name="verbatim">True to leave its text alone.</param>
        /// <exception cref="ArgumentNullException">The control is null.</exception>
        public static void SetVerbatim(Control control, bool verbatim)
        {
            ArgumentNullException.ThrowIfNull(control);
            control.SetValue(VerbatimProperty, verbatim);
        }

        /// <summary>
        /// True when the control's text is data.
        /// </summary>
        /// <param name="control">Control.</param>
        /// <returns>True when verbatim.</returns>
        /// <exception cref="ArgumentNullException">The control is null.</exception>
        public static bool GetVerbatim(Control control)
        {
            ArgumentNullException.ThrowIfNull(control);
            return control.GetValue(VerbatimProperty);
        }

        #endregion

        #region Private-Methods

        private static void Watch(AvaloniaProperty<string?> property)
        {
            property.Changed.Subscribe(new AnonymousObserver<AvaloniaPropertyChangedEventArgs<string?>>(args => OnChanged(args.Sender, property, args.NewValue.GetValueOrDefault(), args.Priority)));
        }

        private static void WatchObject(AvaloniaProperty<object?> property)
        {
            property.Changed.Subscribe(new AnonymousObserver<AvaloniaPropertyChangedEventArgs<object?>>(args => OnChanged(args.Sender, property, args.NewValue.GetValueOrDefault() as string, args.Priority)));
        }

        private static void OnChanged(AvaloniaObject sender, AvaloniaProperty property, string? value, BindingPriority priority)
        {
            if (_Writing || priority != BindingPriority.LocalValue) return;
            if (sender is Control control && (control.GetValue(VerbatimProperty) || control.TemplatedParent != null)) return;
            Dictionary<AvaloniaProperty, HarborTextSource> sources = _Sources.GetValue(sender, s => new Dictionary<AvaloniaProperty, HarborTextSource>());
            if (String.IsNullOrEmpty(value))
            {
                sources.Remove(property);
                return;
            }

            if (sources.TryGetValue(property, out HarborTextSource? known) && String.Equals(known.Shown, value, StringComparison.Ordinal)) return;
            string shown = _Loc.T(value);
            sources[property] = new HarborTextSource { English = value, Shown = shown };
            if (!String.Equals(shown, value, StringComparison.Ordinal)) Write(sender, property, shown);
        }

        // The controls of a window inherit its direction.
        private static void Turn(Window window)
        {
            bool rightToLeft = _Loc.SupportedLocales.Any(l => l.Code == _Loc.Locale && l.Dir == "rtl");
            window.FlowDirection = rightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        }

        private static void Retranslate()
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                foreach (Window window in desktop.Windows) Turn(window);
            foreach (KeyValuePair<AvaloniaObject, Dictionary<AvaloniaProperty, HarborTextSource>> entry in _Sources)
            {
                foreach (KeyValuePair<AvaloniaProperty, HarborTextSource> source in entry.Value.ToList())
                {
                    object? current = entry.Key.GetValue(source.Key);
                    if (!String.Equals(current as string, source.Value.Shown, StringComparison.Ordinal)) continue;
                    string shown = _Loc.T(source.Value.English);
                    source.Value.Shown = shown;
                    Write(entry.Key, source.Key, shown);
                }
            }
        }

        private static void Write(AvaloniaObject target, AvaloniaProperty property, string text)
        {
            _Writing = true;
            try
            {
                target.SetValue(property, text);
            }
            finally
            {
                _Writing = false;
            }
        }

        private static HashSet<string> FixedPhrases()
        {
            HashSet<string> phrases = new HashSet<string>(StringComparer.Ordinal);
            foreach (FieldInfo field in typeof(HarborMessages).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (field.IsLiteral && field.GetRawConstantValue() is string text && !text.Contains("{{", StringComparison.Ordinal)) phrases.Add(text);
            return phrases;
        }

        private static I18nCatalog? Load(string locale)
        {
            I18nCatalog? catalog = Read<I18nCatalog>("index.json");
            if (catalog == null) return null;
            I18nLocalePack? pack = Read<I18nLocalePack>(locale + ".json");
            if (pack != null) catalog.Locales[locale] = pack;
            return catalog;
        }

        private static T? Read<T>(string name) where T : class
        {
            using (Stream? stream = typeof(HarborText).Assembly.GetManifestResourceStream(_Resources + name))
                return stream == null ? null : JsonSerializer.Deserialize<T>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        #endregion
    }
}

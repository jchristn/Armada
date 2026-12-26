namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A language Armada ships, as <c>Resources/i18n/index.json</c> describes it.
    /// </summary>
    public sealed class ShippedLocale
    {
        /// <summary>
        /// BCP 47 code. The translations are in the file of this name.
        /// </summary>
        public string Code { get; set; } = String.Empty;

        /// <summary>
        /// English name shown in pickers.
        /// </summary>
        public string Label { get; set; } = String.Empty;

        /// <summary>
        /// The language's name in itself.
        /// </summary>
        public string NativeLabel { get; set; } = String.Empty;

        /// <summary>
        /// Text direction: <c>ltr</c> or <c>rtl</c>.
        /// </summary>
        public string Dir { get; set; } = "ltr";

        /// <summary>
        /// Other tags that mean this language.
        /// </summary>
        public List<string> Aliases { get; set; } = new List<string>();

        /// <summary>
        /// True while no native speaker has reviewed the translation.
        /// </summary>
        public bool Beta { get; set; } = false;

        /// <summary>
        /// The word "beta" in this language.
        /// </summary>
        public string? BetaLabel { get; set; } = null;

        /// <summary>
        /// The English name a prompt uses, when it is not <see cref="Label"/>.
        /// </summary>
        public string? PromptName { get; set; } = null;
    }
}

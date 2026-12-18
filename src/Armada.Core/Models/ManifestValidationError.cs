namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Why a manifest does not validate, with where in the file.
    /// </summary>
    public class ManifestValidationError
    {
        /// <summary>
        /// Line, counted from 1, or 0 when the error concerns the whole file.
        /// </summary>
        public int Line { get; set; } = 0;

        /// <summary>
        /// Column, counted from 1, or 0.
        /// </summary>
        public int Column { get; set; } = 0;

        /// <summary>
        /// Where in the document, for example employees[2].manager.
        /// </summary>
        public string Path { get; set; } = "";

        /// <summary>
        /// What is wrong and how to fix it.
        /// </summary>
        public string Message { get; set; } = "";
    }
}

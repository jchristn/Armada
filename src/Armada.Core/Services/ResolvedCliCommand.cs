namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A CLI command resolved for a direct process launch (no shell): the file to start and the arguments that go before
    /// the caller's own, for example <c>node</c> and the JavaScript entry point of an npm Windows shim.
    /// </summary>
    public sealed class ResolvedCliCommand
    {
        #region Public-Members

        /// <summary>
        /// The executable to start.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null or empty.</exception>
        public string FileName
        {
            get => _FileName;
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(FileName));
                _FileName = value;
            }
        }

        /// <summary>
        /// Arguments placed before the caller's arguments, in order. Empty for a native executable.
        /// </summary>
        public List<string> PrefixArguments { get; } = new List<string>();

        #endregion

        #region Private-Members

        private string _FileName = "unknown";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="fileName">The executable to start.</param>
        /// <exception cref="ArgumentNullException">fileName is null or empty.</exception>
        public ResolvedCliCommand(string fileName)
        {
            FileName = fileName;
        }

        #endregion
    }
}

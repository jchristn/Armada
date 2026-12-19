namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// The files of a Python package.
    /// </summary>
    internal sealed class PyPiProject
    {
        /// <summary>
        /// The files.
        /// </summary>
        public List<PyPiFile>? Files { get; set; } = null;
    }
}

namespace Armada.Core.Services.Remote
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// Everything a remote employee returns is outside text (AG-2.28, AG-4.13): it is wrapped before a person, a model or the
    /// next stage reads it.
    /// </summary>
    public static class RemoteResultText
    {
        /// <summary>
        /// Wrap what a remote employee returned, labelled with its handle.
        /// </summary>
        /// <param name="text">The text, or null.</param>
        /// <param name="handle">The employee's handle or name, or null.</param>
        /// <returns>The wrapped text, or null for no text.</returns>
        public static string? Wrap(string? text, string? handle)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            return UntrustedContent.Wrap(UntrustedSourceEnum.RemoteEmployee, text, handle);
        }

        /// <summary>
        /// Wrap a short text a remote employee returned inside a line.
        /// </summary>
        /// <param name="text">The text, or null.</param>
        /// <param name="handle">The employee's handle or name, or null.</param>
        /// <returns>The wrapped text on one line, or null for no text.</returns>
        public static string? WrapInline(string? text, string? handle)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            return UntrustedContent.WrapInline(UntrustedSourceEnum.RemoteEmployee, text, handle);
        }
    }
}

namespace Armada.Harbor
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Says whether a Mac has a display the desktop UI can draw on. Avalonia's render timer needs an active display, so
    /// with every display asleep (a locked, idle Mac) the UI fails with -6661 and Harbor falls back to running headless.
    /// Thread safe.
    /// </summary>
    public static class MacDisplayProbe
    {
        private const string _CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

        /// <summary>
        /// The number of active displays, or null when it cannot be read (not macOS, or the call failed). Never throws.
        /// </summary>
        /// <returns>The count, or null.</returns>
        public static int? ActiveDisplayCount()
        {
            if (!OperatingSystem.IsMacOS()) return null;

            try
            {
                int error = CGGetActiveDisplayList(0, IntPtr.Zero, out uint count);
                if (error != 0) return null;
                return (int)count;
            }
            catch (Exception)
            {
                return null;
            }
        }

        [DllImport(_CoreGraphics)]
        private static extern int CGGetActiveDisplayList(uint maxDisplays, IntPtr activeDisplays, out uint displayCount);
    }
}

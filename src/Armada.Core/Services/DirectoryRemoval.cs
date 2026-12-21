namespace Armada.Core.Services
{
    using System;
    using System.IO;

    /// <summary>
    /// Deletes a directory and all it holds, also when it holds read-only files. Git makes its object files read-only, and
    /// Windows, unlike the other systems, refuses to delete such a file. Use this for every directory that may hold a repository.
    /// </summary>
    public static class DirectoryRemoval
    {
        /// <summary>
        /// Delete a directory and all it holds. Nothing happens when it does not exist. A link in it is removed and not followed.
        /// </summary>
        /// <param name="path">Directory.</param>
        /// <exception cref="ArgumentNullException">Thrown when path is null or empty.</exception>
        /// <exception cref="IOException">Thrown when something in it is in use.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the account may not delete something in it.</exception>
        public static void Delete(string path)
        {
            if (String.IsNullOrEmpty(path)) throw new ArgumentNullException(nameof(path));
            if (!Directory.Exists(path)) return;
            // Elsewhere the attribute does not stop a delete, so the walk would only cost time.
            if (OperatingSystem.IsWindows()) ClearReadOnly(path);
            Directory.Delete(path, true);
        }

        /// <summary>
        /// Take the read-only attribute off a directory and all it holds. A link keeps its own, and what it points to is not touched.
        /// </summary>
        /// <param name="path">Directory.</param>
        internal static void ClearReadOnly(string path)
        {
            DirectoryInfo root = new DirectoryInfo(path);
            if ((root.Attributes & FileAttributes.ReparsePoint) != 0) return;
            Clear(root);
            EnumerationOptions below = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true };
            foreach (FileSystemInfo entry in root.EnumerateFileSystemInfos("*", below)) Clear(entry);
        }

        private static void Clear(FileSystemInfo entry)
        {
            try
            {
                if ((entry.Attributes & FileAttributes.ReadOnly) != 0) entry.Attributes &= ~FileAttributes.ReadOnly;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // The delete that follows names what is in the way.
            }
        }
    }
}

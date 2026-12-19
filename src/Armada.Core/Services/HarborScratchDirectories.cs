namespace Armada.Core.Services
{
    using System;
    using System.IO;
    using Armada.Core.Harbor;

    /// <summary>
    /// A Harbor's scratch workspaces (AG-6.8, AG-6.28): directories under <c>{docks folder}/_scratch</c>, named by their
    /// scratch workspace id. The Harbor chooses the path; the Admiral names only the id, and a removal or a measurement
    /// outside that folder is refused.
    /// </summary>
    public static class HarborScratchDirectories
    {
        #region Public-Members

        /// <summary>
        /// Name of the folder under the docks folder that holds scratch workspaces.
        /// </summary>
        public const string FolderName = "_scratch";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The scratch folder of a Harbor's settings.
        /// </summary>
        /// <param name="settings">Harbor dock settings.</param>
        /// <returns>The folder.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the docks folder is not an absolute path.</exception>
        public static string RootOf(HarborDockSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (String.IsNullOrWhiteSpace(settings.DocksDirectory) || !Path.IsPathFullyQualified(settings.DocksDirectory))
                throw new InvalidOperationException("the Harbor has no docks folder; set one in Harbor > Settings > Repositories");
            return Path.Combine(settings.DocksDirectory, FolderName);
        }

        /// <summary>
        /// Carry out a scratch request. Never throws for a request it cannot satisfy: the result says why.
        /// </summary>
        /// <param name="settings">Harbor dock settings.</param>
        /// <param name="request">Request.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings or request is null.</exception>
        public static HarborDockResult Handle(HarborDockSettings settings, HarborDockRequest request)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(request);
            string root = RootOf(settings);
            switch (request.Operation)
            {
                case HarborDockOperationEnum.ProvisionScratch:
                    if (String.IsNullOrWhiteSpace(request.DockName)) return new HarborDockResult { Message = "a scratch workspace needs its id" };
                    string created = Path.Combine(root, HarborRepositoryLocator.SafeName(request.DockName));
                    Directory.CreateDirectory(created);
                    return new HarborDockResult { Success = true, WorktreePath = created, BytesUsed = Measure(created) };
                case HarborDockOperationEnum.ReclaimScratch:
                case HarborDockOperationEnum.MeasureScratch:
                    string? path = request.WorktreePath;
                    if (String.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path) || !HarborDockSettings.IsSameOrUnder(path, root)
                        || String.Equals(Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar), StringComparison.Ordinal))
                        return new HarborDockResult { Message = "refused: " + path + " is not a scratch workspace inside the Harbor's scratch folder (" + root + ")" };
                    if (request.Operation == HarborDockOperationEnum.MeasureScratch)
                        return new HarborDockResult { Success = true, WorktreePath = path, BytesUsed = Directory.Exists(path) ? Measure(path) : 0 };
                    if (Directory.Exists(path)) Directory.Delete(path, true);
                    return new HarborDockResult { Success = true, WorktreePath = path, BytesUsed = 0 };
                default:
                    return new HarborDockResult { Message = "not a scratch operation: " + request.Operation };
            }
        }

        /// <summary>
        /// Bytes in the files under a directory. Links are not followed.
        /// </summary>
        /// <param name="directory">Directory.</param>
        /// <returns>Bytes, or 0 when it does not exist.</returns>
        /// <exception cref="ArgumentNullException">Thrown when directory is empty.</exception>
        public static long Measure(string directory)
        {
            if (String.IsNullOrEmpty(directory)) throw new ArgumentNullException(nameof(directory));
            DirectoryInfo info = new DirectoryInfo(directory);
            if (!info.Exists) return 0;
            long total = 0;
            EnumerationOptions options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (FileInfo file in info.EnumerateFiles("*", options)) total += file.Length;
            return total;
        }

        #endregion
    }
}

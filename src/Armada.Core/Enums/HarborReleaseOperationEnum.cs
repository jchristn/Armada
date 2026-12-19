namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the Admiral asks a Harbor to do for a release that runs there (AG-8.22).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum HarborReleaseOperationEnum
    {
        /// <summary>
        /// Find or clone the repository of a vessel and fetch its newest commits and tags.
        /// </summary>
        Open,

        /// <summary>
        /// Make an empty directory of a release.
        /// </summary>
        CreateDirectory,

        /// <summary>
        /// Remove a directory of a release. A command that still runs in it is stopped.
        /// </summary>
        RemoveDirectory,

        /// <summary>
        /// List the files in a directory.
        /// </summary>
        List,

        /// <summary>
        /// Read a part of a file.
        /// </summary>
        Read,

        /// <summary>
        /// Write a part of a file.
        /// </summary>
        Write,

        /// <summary>
        /// Run a command line in a directory of a release.
        /// </summary>
        Run,

        /// <summary>
        /// Write the home directory and the scripts of a Publish stage next to its files.
        /// </summary>
        Stage,

        /// <summary>
        /// Compare one script and its file with what Armada wrote.
        /// </summary>
        Check,

        /// <summary>
        /// Remove the scripts and the home directory of a Publish stage.
        /// </summary>
        Clear,

        /// <summary>
        /// Push the files of one publish intent, once.
        /// </summary>
        Push,

        /// <summary>
        /// Delete the tag of a container image.
        /// </summary>
        DeleteTag,

        /// <summary>
        /// Close pushes: none of them can begin any more, and the answer says what became of each.
        /// </summary>
        Settle
    }
}

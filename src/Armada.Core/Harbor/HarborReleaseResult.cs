namespace Armada.Core.Harbor
{
    using System.Collections.Generic;

    /// <summary>
    /// What came of one step of a release on a Harbor. Its text was redacted there and never holds a key.
    /// </summary>
    public class HarborReleaseResult : HarborMessage
    {
        /// <summary>Identifier of the request this answers.</summary>
        public string RequestId { get; set; } = "";

        /// <summary>Why the step was not carried out. Null when it was.</summary>
        public string? Error { get; set; } = null;

        /// <summary>Whether the reason was the key.</summary>
        public bool KeyProblem { get; set; } = false;

        /// <summary>The repository or directory, for Open and CreateDirectory.</summary>
        public string? Path { get; set; } = null;

        /// <summary>Whether this Harbor runs on Windows.</summary>
        public bool Windows { get; set; } = false;

        /// <summary>The files of a directory, relative to it.</summary>
        public List<string>? Files { get; set; } = null;

        /// <summary>The part of a file that was read. Null when the file does not exist.</summary>
        public byte[]? Data { get; set; } = null;

        /// <summary>Size of the file in bytes.</summary>
        public long Size { get; set; } = 0;

        /// <summary>What differs, for Check. Null when nothing does.</summary>
        public string? Difference { get; set; } = null;

        /// <summary>The commands that ran.</summary>
        public List<HarborReleaseOutput> Outputs { get; set; } = new List<HarborReleaseOutput>();

        /// <summary>What this Harbor knows of the pushes that were asked about.</summary>
        public List<HarborPushRecord> Pushes { get; set; } = new List<HarborPushRecord>();

        /// <summary>Whether a push or the process of the mission may still run. Ask again.</summary>
        public bool StillRunning { get; set; } = false;
    }
}

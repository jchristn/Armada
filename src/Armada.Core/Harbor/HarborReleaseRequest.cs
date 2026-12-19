namespace Armada.Core.Harbor
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;

    /// <summary>
    /// One step of a release that a Harbor carries out (AG-8.22). It names a key and never carries its value. Every directory is one
    /// that this Harbor made for a release or for the workspace of a run.
    /// </summary>
    public class HarborReleaseRequest : HarborMessage
    {
        /// <summary>Identifier of the request.</summary>
        public string RequestId { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>What to do.</summary>
        public HarborReleaseOperationEnum Operation { get; set; } = HarborReleaseOperationEnum.Open;

        /// <summary>Tenant of the release.</summary>
        public string TenantId { get; set; } = "";

        /// <summary>Release, or null for a preview.</summary>
        public string? ReleaseId { get; set; } = null;

        /// <summary>The mission or release that a key is used for.</summary>
        public string? RunId { get; set; } = null;

        /// <summary>Vessel, for Open.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>Name of the vessel, for Open.</summary>
        public string? VesselName { get; set; } = null;

        /// <summary>Repository address of the vessel, for Open.</summary>
        public string? RepoUrl { get; set; } = null;

        /// <summary>Default branch of the vessel, for Open.</summary>
        public string? DefaultBranch { get; set; } = null;

        /// <summary>Name of the folder to make, for CreateDirectory.</summary>
        public string? Folder { get; set; } = null;

        /// <summary>The directory the step works in.</summary>
        public string? Directory { get; set; } = null;

        /// <summary>A file in the directory, relative to it.</summary>
        public string? FileName { get; set; } = null;

        /// <summary>Where the part of the file begins.</summary>
        public long Offset { get; set; } = 0;

        /// <summary>The part of the file to write.</summary>
        public byte[]? Data { get; set; } = null;

        /// <summary>The command line to run.</summary>
        public string? Command { get; set; } = null;

        /// <summary>Variables of the command. None of them holds a key.</summary>
        public Dictionary<string, string>? Environment { get; set; } = null;

        /// <summary>Milliseconds one command may run.</summary>
        public int TimeoutMs { get; set; } = 0;

        /// <summary>The registry the step is about. A command gets a home directory of its own for it.</summary>
        public PackageRegistry? Registry { get; set; } = null;

        /// <summary>Whether the home directory is for a push.</summary>
        public bool ForPush { get; set; } = false;

        /// <summary>The key, by reference, or null.</summary>
        public SecretReference? Secret { get; set; } = null;

        /// <summary>The variable a command finds the key in.</summary>
        public string? KeyVariable { get; set; } = null;

        /// <summary>Package.</summary>
        public string? Package { get; set; } = null;

        /// <summary>Version.</summary>
        public string? Version { get; set; } = null;

        /// <summary>The scripts of a Publish stage or of a push, in order.</summary>
        public List<PublishStep>? Steps { get; set; } = null;

        /// <summary>The push, named by its publish intent and attempt. A Harbor begins each once in its life.</summary>
        public string? PushId { get; set; } = null;

        /// <summary>The pushes to close, for Settle.</summary>
        public List<string>? PushIds { get; set; } = null;

        /// <summary>The Publish mission whose process is stopped, for Settle.</summary>
        public string? MissionId { get; set; } = null;
    }
}

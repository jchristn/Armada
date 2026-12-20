namespace Armada.Core.Services.Localization
{
    /// <summary>
    /// The sentences that Core and the client build for the Harbor app (the capability summary, refusal text, the freeze
    /// notice, reconnect delays, sign-in and pairing problems, log source names). Each is a phrase key of the shared catalog
    /// and one of <see cref="ServerMessages.Templates"/>, so the Harbor app words a <see cref="ServerMessage"/> in its
    /// language as the other clients word a server message. Thread safe.
    /// </summary>
    public static class HarborMessages
    {
        #region Public-Members

        /// <summary>Capability summary, nothing missing.</summary>
        public const string CapabilitySummary = "Harbor features: {{advertised}} advertised.";

        /// <summary>Capability summary, one feature missing.</summary>
        public const string CapabilitySummaryOneMissing = "Harbor features: {{advertised}} advertised. 1 the Admiral expects is missing.";

        /// <summary>Capability summary, several features missing.</summary>
        public const string CapabilitySummaryMissing = "Harbor features: {{advertised}} advertised. {{missing}} the Admiral expects are missing.";

        /// <summary>Update prompt, one feature missing.</summary>
        public const string UpdatePromptOne = "Harbor update recommended. The Admiral is newer than this Harbor and expects {{features}}. Until you install a newer Harbor, work sent here runs the earlier behavior for it.";

        /// <summary>Update prompt, several features missing.</summary>
        public const string UpdatePromptMany = "Harbor update recommended. The Admiral is newer than this Harbor and expects {{features}}. Until you install a newer Harbor, work sent here runs the earlier behavior for them.";

        /// <summary>One line of the capability details.</summary>
        public const string CapabilityLine = "{{feature}} [{{flag}}]: {{state}}";

        /// <summary>One line of the capability details, for a flag this Harbor does not know.</summary>
        public const string CapabilityUnknownLine = "{{flag}}: {{state}}";

        /// <summary>Capability state: advertised.</summary>
        public const string CapabilityYes = "yes";

        /// <summary>Capability state: not used.</summary>
        public const string CapabilityNotUsed = "not used";

        /// <summary>Capability state: missing.</summary>
        public const string CapabilityMissing = "missing (update recommended)";

        /// <summary>Tray text of a refused link.</summary>
        public const string RefusedBy = "Refused by {{server}}: {{reason}}";

        /// <summary>Status text of a refused link.</summary>
        public const string Refused = "Refused: {{reason}}";

        /// <summary>Detail of a refused link.</summary>
        public const string RefusedDetail = "{{reason}} Trying again in {{delay}}. To try now, click Disconnect, then Connect.";

        /// <summary>A refusal without a reason.</summary>
        public const string NoReason = "No reason was given.";

        /// <summary>Reconnect delay: one second.</summary>
        public const string OneSecond = "1 second";

        /// <summary>Reconnect delay: seconds.</summary>
        public const string Seconds = "{{count}} seconds";

        /// <summary>Reconnect delay: one minute.</summary>
        public const string OneMinute = "1 minute";

        /// <summary>Reconnect delay: minutes.</summary>
        public const string Minutes = "{{count}} minutes";

        /// <summary>Freeze title: everything.</summary>
        public const string FreezeAll = "All work is frozen";

        /// <summary>Freeze detail: everything, no job running.</summary>
        public const string FreezeAllNoJobs = "Nothing new starts on this computer until a person releases the freeze.";

        /// <summary>Freeze detail: everything, one job running.</summary>
        public const string FreezeAllOneJob = "The job running here finishes. Nothing new starts on this computer until a person releases the freeze.";

        /// <summary>Freeze detail: everything, several jobs running.</summary>
        public const string FreezeAllJobs = "The {{count}} jobs running here finish. Nothing new starts on this computer until a person releases the freeze.";

        /// <summary>Freeze title: the one job.</summary>
        public const string FreezeTheJob = "The job running here is frozen";

        /// <summary>Freeze title: every job.</summary>
        public const string FreezeEveryJob = "All {{count}} jobs running here are frozen";

        /// <summary>Freeze title: one of several jobs.</summary>
        public const string FreezeOneOf = "1 of {{total}} jobs running here is frozen";

        /// <summary>Freeze title: some of the jobs.</summary>
        public const string FreezeSomeOf = "{{held}} of {{total}} jobs running here are frozen";

        /// <summary>Freeze detail: one run.</summary>
        public const string FreezeRun = "The run finishes, and nothing follows until a person releases the freeze.";

        /// <summary>Freeze detail: several runs.</summary>
        public const string FreezeRuns = "The runs finish, and nothing follows until a person releases the freeze.";

        /// <summary>Freeze detail: named employees, one run.</summary>
        public const string FreezeWhoRun = "Work of {{names}}. The run finishes, and nothing follows until a person releases the freeze.";

        /// <summary>Freeze detail: named employees, several runs.</summary>
        public const string FreezeWhoRuns = "Work of {{names}}. The runs finish, and nothing follows until a person releases the freeze.";

        /// <summary>Freeze detail: named employees and more, one run.</summary>
        public const string FreezeWhoMoreRun = "Work of {{names}} and {{more}} more. The run finishes, and nothing follows until a person releases the freeze.";

        /// <summary>Freeze detail: named employees and more, several runs.</summary>
        public const string FreezeWhoMoreRuns = "Work of {{names}} and {{more}} more. The runs finish, and nothing follows until a person releases the freeze.";

        /// <summary>Sign-in refused.</summary>
        public const string SignInFailed = "Sign-in failed. Check the email and password, or the code.";

        /// <summary>The Admiral address is not a WebSocket address.</summary>
        public const string SignInBadAddress = "The Admiral address in General is not a ws:// or wss:// address; fix it there first.";

        /// <summary>The account has no password.</summary>
        public const string SignInNoPassword = "This account has no password yet. Sign in to the dashboard with a one-time code and choose one first.";

        /// <summary>Too many attempts.</summary>
        public const string SignInTooMany = "Too many failed sign-in attempts. Wait a few minutes and try again.";

        /// <summary>The Admiral cannot be reached.</summary>
        public const string Unreachable = "Could not reach the Admiral at {{address}}.";

        /// <summary>The Admiral and the Harbor speak different contract versions.</summary>
        public const string ContractMismatch = "This Harbor and the Admiral run versions that do not work together. {{detail}}";

        /// <summary>Not signed in.</summary>
        public const string SignInFirst = "Sign in to the Admiral first.";

        /// <summary>The pairing answer had no credential.</summary>
        public const string NoCredential = "The Admiral returned no credential.";

        /// <summary>The person session ended.</summary>
        public const string SessionEnded = "The session has ended. Sign in again.";

        /// <summary>Pairing refused.</summary>
        public const string PairRefused = "The Admiral did not pair this Harbor: {{error}}";

        /// <summary>Revoking refused.</summary>
        public const string RevokeRefused = "The Admiral did not revoke this Harbor's credential: {{error}}";

        /// <summary>Log source: an Admiral log group.</summary>
        public const string AdmiralLogs = "Admiral: {{category}}";

        /// <summary>The Admiral is not on this machine.</summary>
        public const string AdmiralRemote = "The Admiral is on another machine; use the dashboard for its settings and logs.";

        /// <summary>The Admiral's data directory is missing.</summary>
        public const string AdmiralNoData = "No Armada data directory at {{folder}}.";

        /// <summary>A runtime command is not on PATH.</summary>
        public const string RuntimeNotFound = "'{{command}}' was not found on PATH";

        /// <summary>The command on PATH is another program.</summary>
        public const string RuntimeNotTheCli = "'{{path}}' is not the {{runtime}} CLI";

        /// <summary>Charts: the metrics answer was empty.</summary>
        public const string MetricsEmpty = "The Admiral returned an empty response";

        /// <summary>Charts: no WebSocket address.</summary>
        public const string MetricsNoAddress = "The Admiral address is not a ws:// or wss:// address, so Harbor cannot ask the Admiral for its charts.";

        /// <summary>Charts: no Harbor ID.</summary>
        public const string MetricsNoHarborId = "This Harbor has no ID yet. Save its settings once to create one.";

        /// <summary>Charts: not signed in, local Admiral.</summary>
        public const string MetricsUnauthorizedLocal = "The Admiral needs this Harbor's own sign-in. Choose Pair This Harbor in Settings > General, or set its credential there as the access key.";

        /// <summary>Charts: not signed in.</summary>
        public const string MetricsUnauthorized = "The Admiral needs this Harbor's own sign-in. Choose Pair This Harbor in Settings > General.";

        /// <summary>Charts: forbidden.</summary>
        public const string MetricsForbidden = "Harbor's credential may not read this Harbor's charts. Use an access key of the user who owns this Harbor, or of a tenant administrator.";

        /// <summary>Charts: the Admiral does not know this Harbor.</summary>
        public const string MetricsNotRegistered = "The Admiral has no Harbor with ID {{id}} yet. Charts appear once this Harbor has connected to the Admiral.";

        /// <summary>Charts: the Admiral is older than the Harbor.</summary>
        public const string MetricsOutdated = "The Admiral needs updating: it is older than this Harbor and does not have Harbor charts. Update the Admiral to see them.";

        /// <summary>Charts: the Admiral cannot be reached.</summary>
        public const string MetricsOffline = "Cannot reach the Admiral. The charts load again when it is back.";

        /// <summary>Charts: an HTTP error.</summary>
        public const string MetricsHttp = "The Admiral could not return the charts (HTTP {{status}}).";

        /// <summary>Charts: another failure.</summary>
        public const string MetricsFailed = "The Admiral could not return the charts.";

        #endregion
    }
}

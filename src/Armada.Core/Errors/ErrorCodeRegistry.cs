namespace Armada.Core.Errors
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// Every code a caller can receive when an act is refused or work waits, with what to do about it. A code that product
    /// code raises and this table lacks fails Services.ErrorCodes or Services.SourceGuards. Reasons that only explain a
    /// result, such as why a captain was chosen or what a health check found, have their own catalogs and are not here.
    /// </summary>
    public static class ErrorCodeRegistry
    {
        /// <summary>
        /// The entries: categories, refusals, waits, then the codes 2.0.0 is still to raise.
        /// </summary>
        public static IReadOnlyList<ErrorCodeEntry> Entries { get; } = new List<ErrorCodeEntry>
        {
            Category("BadRequest", "The request is missing something or a value is wrong.", "Fix the request. The message or Data names the field."),
            Category("NotAuthorized", "No credential was sent, or it is not valid.", "Sign in or send a valid credential."),
            Category("Forbidden", "The caller is known and lacks the permission.", "Ask an administrator for the permission."),
            Category("NotFound", "The entity does not exist or the caller cannot see it.", "Check the id."),
            Category("Conflict", "The state of the entity does not allow the act, or a unique value is taken.", "Read the entity again, then decide."),
            Category("SlowDown", "Too many requests.", "Wait, then retry more slowly."),
            Category("InternalError", "The server failed unexpectedly.", "Retry once, then report it with the request id."),
            Category("UnprocessableEntity", "The request is well formed and cannot be carried out.", "Read Data and change the request."),
            Category("NotImplemented", "The operation is not supported here.", "Use another runtime or server."),
            Category("ServiceUnavailable", "A service the operation needs is not available.", "Retry later."),
            Category("GatewayTimeout", "The operation timed out waiting for something else.", "Retry later."),
            Category("InvalidArgument", "An argument is missing, malformed or out of range.", "Fix the argument."),
            Category("Unavailable", "A service the operation needs is not configured or not available.", "Retry later, or have it configured."),
            Category("Failed", "An MCP tool failed for a reason with no category of its own.", "Read the message."),
            Category("RequestTimeout", "The request took longer than the server allows.", "Retry, or ask for less at once."),
            Category("UnknownAction", "The WebSocket command does not exist.", "Check the command name."),

            Refusal("Removed", "The route, tool or command left in the release the answer names.", "Use the replacement the answer names."),
            Refusal("ContractMismatch", "The client and the Admiral are on different contract majors.", "Update the side the answer names."),
            Refusal("DuplicateEntity", "A value that must be unique is already taken.", "Choose another value."),
            Refusal("CollectionLimitExceeded", "A list in the request is longer than allowed.", "Send fewer items."),
            Refusal("PagingValueInvalid", "A paging number in the querystring of a list is not a whole number.", "Send a whole number, or leave it out."),
            Refusal("PagingStyleMixed", "A list query combined ContinuationToken with Skip, or with BeforeSequence for the messages of a conversation.", "Send one of them."),
            Refusal("ContinuationTokenInvalid", "The continuation token is damaged or from another version.", "Send it exactly as received, or start over without it."),
            Refusal("ContinuationTokenMismatch", "The continuation token was issued for another list, filter or order.", "Keep the query the same while following a token, or start over without it."),
            Refusal("TenantLimitExceeded", "The tenant is at a limit of its entitlements.", "Remove something, or ask for a higher limit."),
            Refusal("StorageLimitExceeded", "An artifact, its lineage, or the tenant's artifact or scratch storage would pass its size limit.", "Remove something, or ask for a higher limit."),
            Refusal("SecretInContent", "The redactor found a secret in an artifact. The rule that matched is named; nothing was stored.", "Remove the secret and send it again."),
            Refusal("HostedModeRefused", "The act is off while the Admiral runs in hosted mode.", "Use the way the message names."),
            Refusal("ManifestInvalid", "The organization manifest does not validate. Data.Errors names the line of each error.", "Fix the lines named, preview again, then apply."),
            Refusal("PlanDoesNotFit", "The slices of the dispatch do not pass the plan validator or the fit check. Data.Report names the slice and the field of each finding.", "Fix the slices named, or run preview_fit until the plan fits, then dispatch again."),
            Refusal("NoEmployeeForDuty", "The work asks for Research or Triage, and no employee that could be chosen has the duty, the built-in one included. Data.Duty names it.", "Name an employee that has the duty, share one, or hire one."),
            Refusal("OutboundUrlRefused", "The address is private or otherwise not allowed.", "Use an address the Admiral may call."),
            Refusal("ManagerNotFound", "The manager or successor named is not in the tenant, or the caller cannot see it.", "Check the employee id."),
            Refusal("ManagerRetired", "The manager or successor named is retired.", "Name an active employee."),
            Refusal("Cycle", "The move would put an employee below itself.", "Choose a manager outside its own team."),
            Refusal("TooDeep", "The organization tree would pass its depth limit.", "Choose a manager nearer the root."),
            Refusal("FolderCycle", "The move would put a folder of conversations into itself or its own branch.", "Choose a folder outside its branch."),
            Refusal("FolderTooDeep", "Folders of conversations would be nested more than 5 levels deep.", "Choose a folder nearer the top."),
            Refusal("TooManyFolders", "The person has 200 folders with the executive.", "Delete a folder, or use one that exists."),
            Refusal("FolderFull", "The folder would hold more than 1000 conversations.", "Choose another folder, or take conversations out of it."),
            Refusal("QuestionOpen", "The conversation has open questions, and it holds one open set at a time.", "End the turn. The person's answer starts the next one."),
            Refusal("QuestionClosed", "The questions were answered, dismissed or superseded by a message before.", "Read the conversation again. The first answer counts; write a message to add to it."),
            Refusal("NoConversation", "ask_user was called by a run that is no turn of a conversation, such as a mission.", "Use escalate to ask the manager."),
            Refusal("SuccessorRequired", "The employee has direct reports and nobody to take them.", "Name a successor."),
            Refusal("TooManyReports", "The manager has as many direct reports as one may have.", "Choose another manager."),
            Refusal("Locked", "A person locked the employee, or a field the change touches, against retuning.", "Ask the person to unlock it, or leave that field alone."),
            Refusal("EvidenceRequired", "A self-initiated retune must cite records that exist and concern the employee.", "Cite missions, stage outcomes, submissions or memories of the employee."),
            Refusal("TrialRequired", "The authority the retune rests on requires a trial.", "Send the retune again with a trial or a shadow run."),
            Refusal("ShadowUnsupported", "No captain that can run the employee can enforce a read-only run.", "Add a captain whose runtime has a read-only mode, or use a trial."),
            Refusal("NotRetired", "Only a retired employee can be restored.", "Check the employee."),
            Refusal("RetuneLimitReached", "The caller made as many retunes in the period as its authority allows.", "Wait for the period to pass, or ask your manager."),
            Refusal("ShadowRun", "A shadow run called a tool that writes. A shadow run only reads and submits.", "Put what you would have done in the result."),
            Refusal("TrialRunning", "The employee already has a trial or a shadow run.", "Wait for it to end, or stop it."),
            Refusal("VesselCheckoutUnavailable", "No host has a checkout of the vessel for the act.", "Connect a Harbor that has the checkout."),
            Refusal("RunEnded", "The run of the token is over.", "Nothing. The run has no further acts."),
            Refusal("RuntimeLoginInUse", "Captains still use the login.", "Move or delete those captains first."),
            Refusal("RuntimeLoginMismatch", "The login belongs to another runtime or host than the captain.", "Choose a login that matches."),
            Refusal("RuntimeLoginOperationsUnavailable", "This server cannot run login operations.", "Run them on the host that holds the login."),
            Refusal("RuntimeLoginUnsupportedOnHost", "The host of the login does not support the operation.", "Update the Harbor, or use another host."),
            Refusal("RuntimeLoginUnavailable", "The host of the login cannot be reached.", "Connect the Harbor and retry."),
            Refusal("RuntimeLoginBusy", "Another operation on the login is running.", "Wait for it to end, then retry."),
            Refusal("UnknownTemplateVariable", "A fleet action template names a variable that does not exist.", "Use one of the variables Data lists."),
            Refusal("InvalidJsonValue", "A field of the JSON body has a value of the wrong type or range.", "Fix the field Data names."),
            Refusal("MalformedJson", "The body is not valid JSON.", "Fix the syntax."),
            Refusal("UnknownArgument", "An MCP call sent an argument the tool does not have.", "Remove it. Read the tool schema."),
            Refusal("UnknownFilter", "A list query named a filter that the list does not take.", "Remove it. The answer names the filters the list takes."),
            Refusal("FilterValueInvalid", "A filter of a list query has a value the list cannot read.", "Send one of the values the message names."),
            Refusal("EnvironmentOverride", "The usage selection policy comes from the environment and is read-only here.", "Change the environment variables and restart."),
            Refusal("EnforcementUnavailable", "This server cannot enforce usage selection.", "Choose Observe or Disabled."),
            Refusal("SettingsRevisionConflict", "The usage selection policy changed after it was read.", "Read the settings again, then save."),
            Refusal("StaleConcurrencyRevision", "The concurrency settings changed after they were read.", "Read the settings again, then save."),
            Refusal("UsageSelectionUnavailable", "The server cannot save the usage selection policy now.", "Retry later."),
            Refusal("InvalidUsageSelection", "A number in the usage selection policy is not valid.", "Fix the field Data names."),
            Refusal("InvalidWeathertopSettings", "The Weathertop address is not an absolute http or https URL.", "Fix the address."),
            Refusal("InvalidExecutiveCaptains", "The captains for conversations and disputes hold an entry that cannot be saved.", "Change the entry the message names."),
            Refusal("InvalidRuntimeLogins", "A runtime login setting has a wrong value.", "Fix the field Data names."),
            Refusal("RuntimeLoginConflict", "The login conflicts with one that exists.", "Read the message, then change the login."),
            Refusal("RecoveryRevisionConflict", "The recovery state changed after it was read.", "Read it again, then retry."),
            Refusal("HierarchyHasUnfinishedDescendants", "Missions below this one have not finished.", "Finish or cancel them, or purge with cascade."),
            Refusal("CaptureDisabled", "Usage capture is off for the server or for the captain.", "Turn it on in the usage settings."),
            Refusal("NoMembers", "No captain uses the account whose usage was asked for.", "Choose an account a captain uses."),
            Refusal("Cooldown", "The usage of the account was read a short time ago.", "Wait until NextEligibleUtc."),
            Refusal("LeaseHeld", "Another server is reading the usage of the account.", "Wait, then read the latest usage."),
            Refusal("HostUnresolved", "No host is known for the sign-in of the captain.", "Select a credential Harbor in the capture settings."),
            Refusal("HostDisabled", "The Harbor that holds the sign-in is disabled.", "Enable it, or select another Harbor."),
            Refusal("HostUnavailable", "The Harbor that holds the sign-in is not connected.", "Connect it, then retry."),
            Refusal("BlackBoxActionsUnavailable", "Black box actions are not available on this server.", "Use a server where they are configured."),
            Refusal("BlackBoxConfirmationRequired", "The black box act needs an explicit confirmation.", "Send it again with the confirmation."),
            Refusal("BlackBoxDeleting", "The black box entry is being deleted.", "Nothing. It is going away."),
            Refusal("BlackBoxNotFound", "The black box entry does not exist.", "Check the id."),
            Refusal("BlackBoxObjectCorrupt", "A stored black box object does not match its hash.", "Report it. The object cannot be read."),
            Refusal("BlackBoxObjectMissing", "A stored black box object is gone.", "Nothing. Retention or a deletion removed it."),
            Refusal("BlackBoxStoreUnavailable", "The black box store cannot be reached.", "Retry later."),
            Refusal("PathNotVisibleToAdmiral", "The Admiral cannot see the directory to import.", "Use a path on the Admiral host."),
            Refusal("CandidateLimitReached", "Discovery stopped at its limit of candidates.", "Import a narrower directory."),
            Refusal("VesselAlreadyExists", "A vessel already has this directory or remote URL.", "Use that vessel."),
            Refusal("NotSelected", "The candidate was not selected for the import.", "Select it and import again."),
            Refusal("NotImportable", "The candidate is not a repository that can be imported.", "Choose another directory."),
            Refusal("PathMissing", "The directory was gone when the import ran.", "Check the path and import again."),
            Refusal("CreateFailed", "The vessel could not be created.", "Read the outcome message."),
            Refusal("Cancelled", "The import was cancelled before this candidate.", "Import again."),
            Refusal("PathNotAllowed", "The path is outside the allowed import roots.", "Use an allowed root, or have it added."),
            Refusal("HarborNotSupported", "Discovery on a Harbor is not supported.", "Import on the Admiral host."),
            Refusal("InvalidRequest", "The import request lacks something or has a wrong value.", "Fix the request."),
            Refusal("BatchNotFound", "The import batch does not exist.", "Check the id."),
            Refusal("BatchBusy", "The batch is already being imported.", "Wait for it to end."),
            Refusal("DirectoryNotFound", "The directory does not exist.", "Check the path."),
            Refusal("CategorizationCaptainRequired", "Categorizing an import needs a captain and none was named.", "Name a captain."),
            Refusal("CategorizationCaptainNotFound", "The captain named for the categorization does not exist.", "Name another captain."),
            Refusal("IdempotencyConflict", "The key was used before with a different request.", "Send a new key."),

            new ErrorCodeEntry("Frozen", ErrorCodeKindEnum.Refusal, "A freeze holds the scope.", "Wait for the release, and do not retry.", alsoWait: true),
            Refusal("GuardTripped", "A guard refused the act. The guard field names it, with the limit and how much is used.", "Follow the row of that guard: wait, escalate or stop."),
            Refusal("PersonOnly", "Only a signed-in person may do it.", "Stop. No token can do it unless its owner lent it that kind."),
            Refusal("FactoryResetSqliteOnly", "Factory reset works on a SQLite database only. Nothing was deleted.", "Drop and create the database with its own tools while Armada is stopped, then start Armada."),
            Refusal("FactoryResetWorkRunning", "A captain is working, so the factory reset deleted nothing.", "Stop all captains, then reset again."),
            Refusal("FactoryResetIncomplete", "The factory reset stopped part way. Data.Deleted lists what was reset and Data.Failed the step that failed.", "Stop Armada, delete what is left by hand, then start Armada."),
            Refusal("HarborOwnerOnly", "Only the Harbor's owner or a server administrator may run a command on it.", "Ask the Harbor's owner or a server administrator to probe it."),
            Refusal("ServerAdminOnly", "The act concerns the whole server, and only a server administrator does it. The run of an employee is refused at once, and nothing waits for an approver.", "Stop, and tell the person to ask a server administrator to run it."),
            Refusal("AdmiralHostAdminOnly", "The Admiral holds more than one tenant, and only a server administrator may run a command on its own host, which holds every tenant's records.", "Set the vessel's preferred Harbor to run it on a Harbor, or ask a server administrator."),

            Wait("AwaitingDispatch", "Nothing blocks the mission. The next dispatch pass takes it.", "Wait. It starts by itself."),
            Wait("VesselMissing", "The mission has no vessel, or the vessel is gone.", "Choose a vessel, or cancel the mission."),
            Wait("VesselMisconfigured", "The vessel has the same directory as its local path and its working directory.", "Fix the vessel."),
            Wait("DependencyNotFinished", "The mission it depends on has not finished.", "Wait. It starts by itself."),
            Wait("DependencyHandoffPending", "The stage before it finished and the handoff is being prepared.", "Wait. It starts by itself."),
            Wait("WaitingForVoyageWorkers", "It comes after other missions of the voyage that still run.", "Wait. It starts by itself."),
            Wait("VesselBroadScopeMissionActive", "A broad-scope mission holds the vessel.", "Wait. It starts by itself."),
            Wait("BroadScopeWaitingForVessel", "It is broad scope and other missions run on the vessel.", "Wait. It starts by itself."),
            Wait("NoCaptains", "No captain exists.", "Create a captain."),
            Wait("NoIdleCaptain", "Every captain is busy.", "Wait. It starts by itself."),
            Wait("NoEligibleCaptain", "No captain may take the stage.", "Add or free a captain that matches."),
            Wait("LaunchFailing", "The captain could not be started. It is tried again after a backoff.", "Read the reason on the mission and fix the host."),
            Wait("PlacementWaiting", "No host can take the work tree yet.", "Connect a Harbor with what the mission needs, or wait."),
            Wait("BranchInUse", "Another mission works on the same branch.", "Wait. It starts by itself."),
            Wait("BranchHeld", "Another worktree on the host still has the branch.", "Wait. If the summary names a path and not a dock that is being released, switch that worktree to another branch."),
            Wait("VesselVoyageLimit", "The vessel runs its limit of voyages.", "Wait. It starts by itself."),
            Wait("VoyageMissionLimit", "The voyage runs its limit of missions.", "Wait. It starts by itself."),
            Wait("GlobalMissionLimit", "The Admiral runs its limit of missions.", "Wait. It starts by itself."),
            Wait("CaptainConcurrencyLimit", "Every captain that may take it has no free slot.", "Wait. It starts by itself."),
            Wait("RuntimeMissionLimit", "The runtimes that may take it are at their limit.", "Wait. It starts by itself."),
            Wait("EndpointMissionLimit", "The endpoints that may take it are at their limit.", "Wait. It starts by itself."),
            Wait("EndpointUnavailable", "The endpoint is disabled, unhealthy or paused after failures.", "Check the endpoint, or wait."),
            Wait("ParentNotFinished", "Its parent mission has not finished.", "Wait. It starts by itself."),
            Wait("LoginConcurrencyLimit", "The login runs its limit of missions.", "Wait. It starts by itself."),
            Wait("HarborLacksRuntimeLogins", "The Harbor of the login is too old to use it.", "Update the Harbor."),
            Wait("LoginInactive", "The login is drained or inactive.", "Activate the login."),
            Wait("SliceParallelLimit", "The plan runs its limit of slices.", "Wait. It starts by itself."),
            Wait("SliceOverlap", "Another unfinished slice touches the same files.", "Wait. It starts by itself."),
            Wait("TenantSuspended", "The tenant is suspended, inactive or being deleted.", "Ask an administrator of the Admiral."),
            Wait("TenantConcurrencyLimit", "The tenant runs its limit of missions.", "Wait. It starts by itself."),
            Wait("WaitingForCapacity", "The stage waits for a free captain or slot.", "Wait. It starts by itself."),
            Wait("WaitingOnDependency", "The stage waits for an earlier one.", "Wait. It starts by itself."),
            Wait("WaitingForApproval", "It waits for a person to answer, for example a stage that was stopped on a command prompt. Its work is kept.", "Answer it in Needs You."),
            Wait("HeldForReview", "The stage finished and a person has to review it.", "Approve or deny the review."),
            Wait("AwaitingLanding", "The work waits in the merge queue or for its pull request.", "Merge the pull request, or wait."),
            Wait("LandingInProgress", "The work is being tested or merged.", "Wait. It starts by itself."),
            Wait("LandingFailed", "The work could not land.", "Read the landing error and retry the landing."),
            Wait("BackingOff", "The stage failed to start and waits before the next try.", "Wait. It starts by itself."),
            Wait("OverBudget", "The stage used its time budget.", "Extend it, or stop it."),
            Wait("PausedForPerson", "The stage cannot go on without a person.", "Read the reason on the stage and answer it."),
            Wait("RecoveryPending", "The captain stopped and recovery will start the stage again.", "Wait. It starts by itself."),
            Wait("Unknown", "The voyage is open and no rule explains why.", "Report it."),

            Refusal("AuthorityRequired", "The act is outside the authority of the employee.", "Ask one of the approvers the answer names."),
            Refusal("ElevationRequired", "The act needs fresh proof that its person is present.", "Authenticate again and retry. A token cannot."),
            Refusal("Stale", "What an approval was based on has moved.", "Read the item again and answer the new one."),
            Refusal("ProposalChanged", "The proposal asks for something else than when it was read: its tool or arguments changed, so the approval did not run. It still waits.", "Read the proposal again, and approve or deny what it asks now."),
            Refusal("AccountHeld", "Somebody outside the tenant changed the account of this administrator, which may not reveal, lend or run commands on hosts yet. The message says from when.", "Wait, or ask another administrator of the tenant."),
            Refusal("NotRevealable", "The Admiral holds no copy of the value.", "Read it where the answer says it lives."),
            Refusal("OutsideRevealScope", "The personal token may not reveal this secret: its reveal scope does not name it.", "Ask a tenant admin to add the secret to the token's reveal scope."),
            Refusal("RevealScopeSuspended", "The admin who scoped the token to this secret is no longer an admin of the tenant.", "Ask another tenant admin to confirm the scope by setting it again."),
            Refusal("NotDirectReport", "Work can be assigned only to a direct report of the employee that assigns it.", "Assign it to one of your direct reports, or ask your manager to assign it."),
            Refusal("NotExposed", "An outside caller addressed an employee that is not exposed to it.", "Ask the owner of the employee."),
            Refusal("NoFittingDuty", "The employee has no duty that does what the request asks: work on a vessel needs a duty that runs missions, and a question needs a duty that runs turns.", "Ask another employee, or ask a question without naming a vessel."),
            new ErrorCodeEntry("RemoteUnavailable", ErrorCodeKindEnum.Refusal, "The agent behind a remote employee cannot be reached, or its changed Agent Card is not approved.", "Retry later, or route the work to another employee.", alsoWait: true),
            Refusal("MemoryVersionConflict", "The note changed after you read it.", "Read it again and apply your change to the version in Data.CurrentVersion."),
            Refusal("MemoryPinLimit", "The owner's pinned notes are at their limit in count or size.", "Unpin a note, or shorten one, then pin again. Memory.PinnedNotesPerEmployee and Memory.PinnedBytesPerEmployee set the limit."),
            Refusal("MemoryNotAllowed", "The caller may not write or pin this note: a run writes only its own employee's notes, Team needs direct reports, Organization needs a root, and only a manager pins a note from untrusted content.", "Write the note as its owner, or ask a manager above it to pin it."),
            Refusal("MemoryPrivateConversation", "A turn of a private conversation never writes shared memory.", "Write the note from a shared conversation or a mission."),
            Refusal("ScheduleOutOfBounds", "A standing order's interval or cron schedule is outside the floor of 5 minutes and the ceiling of 7 days.", "Change the interval or the cron expression as the message says."),
            Refusal("CronNeverFires", "A standing order's cron expression never comes due.", "Check the day of month and the month of the expression."),
            Refusal("WakeOutcomeRefused", "A wake reports one outcome, from the turn that holds it, and it already has one or another run holds it.", "Do not report again; the wake has ended."),
            Refusal("WakeTimeOutOfBounds", "A one-time wake is asked for less than a minute or more than 30 days from now.", "Give a later or an earlier time; use a standing order for something that repeats."),
            Refusal("WakeLimitReached", "The employee has as many one-time wakes waiting as it may (wakes.maxWaitingPerEmployee).", "Cancel one that is no longer needed, or put two in one wake."),
            Refusal("RemoteNotWakeable", "A standing order or a trigger is aimed at a remote employee, whose agent holds no thread or wake in Armada.", "Aim at the employee it reports to, which can assign it work, or assign the work yourself."),
            Refusal("BadSignature", "The delivery to a trigger is not signed with its secret, or the signed time is more than 300 seconds off.", "Sign the exact body with the trigger's secret and the current time; see docs/TRIGGERS.md."),
            Refusal("Replayed", "The trigger already received a delivery with this signature or delivery id.", "Nothing. The first delivery was taken; send a new delivery with a new signature."),
            Refusal("PayloadTooLarge", "The body posted to a trigger is larger than 256 KiB.", "Send less, or send a link to the rest."),
            Refusal("TriggerDisabled", "The trigger is turned off.", "Turn it on, or send to another trigger."),
            Refusal("AuthorityNotHeld", "A trigger may name only authority its employee holds.", "Grant the authority to the employee first, or leave it out."),
            Refusal("NoLine", "The caller has no line to the employee it addressed.", "Go through the common manager the answer names."),
            Refusal("ConsultUnsupported", "No captain that may run the employee can hold itself to reading, so it takes no consults.", "Give the employee a Claude Code or Codex captain, or send it a message."),
            Refusal("ConsultReadOnly", "A turn that answers a consult called a tool that writes.", "Put what you found in the answer."),
            Refusal("ThreadClosed", "The message thread is closed.", "Start a new thread."),
            Refusal("AlreadyAnswered", "Somebody, or the same person on another device, answered the item first. The answer names who, what and when.", "Nothing. Your answer was not saved; the first one counts."),
            Refusal("DisputeDecided", "A manager already decided the finding.", "Follow the decision."),
            Refusal("ReleaseBlocked", "A release precondition does not hold. The answer names the condition.", "Fix the condition named, or ask the person who can."),
            Wait("WaitingForApprover", "The person who asked could not do the act, so it waits for somebody who can.", "Ask one of the approvers the proposal names."),
            Wait("NoCaptainInAllowedSet", "No captain the employee is allowed to use can take the work.", "Restart the mission with a captain you choose, or dispatch it again after widening the allowed captains."),
            Wait("LoginSignedOut", "The login of every captain that could run the work is signed out, expired or unreachable.", "Sign the login in again, or verify it."),
            Wait("DispatchParallelLimit", "The employee that dispatched the work already runs as much work as its Dispatch authority allows at once.", "Wait. It starts when one of the employee's voyages or missions finishes, or raise the parallel limit."),
            Wait("AllowanceExhausted", "The vendor allowance of every captain that could run the work is used up.", "Wait for the reset, or add a captain on another login."),
            Wait("AwaitingAmendment", "The work waits for a change to the plan.", "Wait. It starts when the finding about the plan is answered."),
            Wait("AwaitingAnswer", "The work waits for the answer to an escalation.", "Answer the escalation.")
        };

        private static readonly Dictionary<string, ErrorCodeEntry> _ByCode = Entries.ToDictionary(e => e.Code, StringComparer.Ordinal);

        /// <summary>
        /// Find a code.
        /// </summary>
        /// <param name="code">The code, as it is sent.</param>
        /// <returns>The entry, or null when the registry has none.</returns>
        public static ErrorCodeEntry? Find(string? code)
        {
            return code != null && _ByCode.TryGetValue(code, out ErrorCodeEntry? entry) ? entry : null;
        }

        /// <summary>
        /// The field that carries codes of a kind on a surface. Every code of the kind is in the same field.
        /// </summary>
        /// <param name="kind">What the code says.</param>
        /// <param name="surface">Surface.</param>
        /// <returns>The field, as a path in the answer.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The kind or the surface is not a defined value.</exception>
        public static string FieldFor(ErrorCodeKindEnum kind, ErrorSurfaceEnum surface)
        {
            string? field = kind switch
            {
                ErrorCodeKindEnum.Category => Pick(surface, "Error", "ErrorCode", "code", "error.code"),
                ErrorCodeKindEnum.Refusal => Pick(surface, "Data.Code", "Code", "data.code", "error.data[].reason"),
                ErrorCodeKindEnum.Wait => Pick(surface, "AssignmentBlocker.Reason", "AssignmentBlocker.Reason", "assignmentBlocker.reason", "status.message.metadata.waitReason"),
                _ => null
            };
            return field ?? throw new ArgumentOutOfRangeException(nameof(kind), "No field is set for " + kind + " on " + surface + ".");
        }

        private static string? Pick(ErrorSurfaceEnum surface, string rest, string mcp, string webSocket, string a2a)
        {
            return surface switch
            {
                ErrorSurfaceEnum.Rest => rest,
                ErrorSurfaceEnum.Mcp => mcp,
                ErrorSurfaceEnum.WebSocket => webSocket,
                ErrorSurfaceEnum.A2A => a2a,
                _ => null
            };
        }

        private static ErrorCodeEntry Category(string code, string meaning, string action)
        {
            return new ErrorCodeEntry(code, ErrorCodeKindEnum.Category, meaning, action);
        }

        private static ErrorCodeEntry Refusal(string code, string meaning, string action)
        {
            return new ErrorCodeEntry(code, ErrorCodeKindEnum.Refusal, meaning, action);
        }

        private static ErrorCodeEntry Wait(string code, string meaning, string action)
        {
            return new ErrorCodeEntry(code, ErrorCodeKindEnum.Wait, meaning, action);
        }

        private static ErrorCodeEntry Planned(string code, ErrorCodeKindEnum kind, string meaning, string action, string item)
        {
            return new ErrorCodeEntry(code, kind, meaning, action, item);
        }
    }
}

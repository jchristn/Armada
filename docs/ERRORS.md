# Error codes

Every code that Armada sends when an act is refused or work waits, and what to do about it. Read the code in a program and
show the message to a person: messages change between releases, codes do not.

This page is generated from `src/Armada.Core/Errors/ErrorCodeRegistry.cs` by `scripts/common/generate-api-surface.sh`.
`Docs.ApiReferences` fails when it is out of date.

## Where the code is

There are three kinds of code. Each has its own field, and one answer can carry a category and a refusal together.

| Kind | REST | MCP | WebSocket | A2A |
|---|---|---|---|---|
| [Categories](#categories) | `Error` | `ErrorCode` | `code` | `error.code` |
| [Refusals](#refusals) | `Data.Code` | `Code` | `data.code` | `error.data[].reason` |
| [Waits](#waits) | `AssignmentBlocker.Reason` | `AssignmentBlocker.Reason` | `assignmentBlocker.reason` | `status.message.metadata.waitReason` |

The shape of a whole answer is in [REST_API.md](REST_API.md#error-responses), [MCP_API.md](MCP_API.md),
[WEBSOCKET_API.md](WEBSOCKET_API.md) and [A2A_API.md](A2A_API.md). Codes that only explain a result, such as why a captain was
chosen, are described with the route that returns them and are not listed here.

## Categories

The broad class of a failure, close to an HTTP status. Every failed call has one.

| Code | When it is sent | What to do |
|---|---|---|
| `BadRequest` | The request is missing something or a value is wrong. | Fix the request. The message or Data names the field. |
| `Conflict` | The state of the entity does not allow the act, or a unique value is taken. | Read the entity again, then decide. |
| `Failed` | An MCP tool failed for a reason with no category of its own. | Read the message. |
| `Forbidden` | The caller is known and lacks the permission. | Ask an administrator for the permission. |
| `GatewayTimeout` | The operation timed out waiting for something else. | Retry later. |
| `InternalError` | The server failed unexpectedly. | Retry once, then report it with the request id. |
| `InvalidArgument` | An argument is missing, malformed or out of range. | Fix the argument. |
| `NotAuthorized` | No credential was sent, or it is not valid. | Sign in or send a valid credential. |
| `NotFound` | The entity does not exist or the caller cannot see it. | Check the id. |
| `NotImplemented` | The operation is not supported here. | Use another runtime or server. |
| `RequestTimeout` | The request took longer than the server allows. | Retry, or ask for less at once. |
| `ServiceUnavailable` | A service the operation needs is not available. | Retry later. |
| `SlowDown` | Too many requests. | Wait, then retry more slowly. |
| `Unavailable` | A service the operation needs is not configured or not available. | Retry later, or have it configured. |
| `UnknownAction` | The WebSocket command does not exist. | Check the command name. |
| `UnprocessableEntity` | The request is well formed and cannot be carried out. | Read Data and change the request. |

## Refusals

The exact reason an act was refused. A program that can act on the reason reads this code before the category.

| Code | When it is sent | What to do |
|---|---|---|
| `AccountHeld` | Somebody outside the tenant changed the account of this administrator, which may not reveal, lend or run commands on hosts yet. The message says from when. | Wait, or ask another administrator of the tenant. |
| `AdmiralHostAdminOnly` | The Admiral holds more than one tenant, and only a server administrator may run a command on its own host, which holds every tenant's records. | Set the vessel's preferred Harbor to run it on a Harbor, or ask a server administrator. |
| `AlreadyAnswered` | Somebody, or the same person on another device, answered the item first. The answer names who, what and when. | Nothing. Your answer was not saved; the first one counts. |
| `AuthorityNotHeld` | A trigger may name only authority its employee holds. | Grant the authority to the employee first, or leave it out. |
| `AuthorityRequired` | The act is outside the authority of the employee. | Ask one of the approvers the answer names. |
| `BadSignature` | The delivery to a trigger is not signed with its secret, or the signed time is more than 300 seconds off. | Sign the exact body with the trigger's secret and the current time; see docs/TRIGGERS.md. |
| `BatchBusy` | The batch is already being imported. | Wait for it to end. |
| `BatchNotFound` | The import batch does not exist. | Check the id. |
| `BlackBoxActionsUnavailable` | Black box actions are not available on this server. | Use a server where they are configured. |
| `BlackBoxConfirmationRequired` | The black box act needs an explicit confirmation. | Send it again with the confirmation. |
| `BlackBoxDeleting` | The black box entry is being deleted. | Nothing. It is going away. |
| `BlackBoxNotFound` | The black box entry does not exist. | Check the id. |
| `BlackBoxObjectCorrupt` | A stored black box object does not match its hash. | Report it. The object cannot be read. |
| `BlackBoxObjectMissing` | A stored black box object is gone. | Nothing. Retention or a deletion removed it. |
| `BlackBoxStoreUnavailable` | The black box store cannot be reached. | Retry later. |
| `Cancelled` | The import was cancelled before this candidate. | Import again. |
| `CandidateLimitReached` | Discovery stopped at its limit of candidates. | Import a narrower directory. |
| `CaptureDisabled` | Usage capture is off for the server or for the captain. | Turn it on in the usage settings. |
| `CategorizationCaptainNotFound` | The captain named for the categorization does not exist. | Name another captain. |
| `CategorizationCaptainRequired` | Categorizing an import needs a captain and none was named. | Name a captain. |
| `CollectionLimitExceeded` | A list in the request is longer than allowed. | Send fewer items. |
| `ConsultReadOnly` | A turn that answers a consult called a tool that writes. | Put what you found in the answer. |
| `ConsultUnsupported` | No captain that may run the employee can hold itself to reading, so it takes no consults. | Give the employee a Claude Code or Codex captain, or send it a message. |
| `ContinuationTokenInvalid` | The continuation token is damaged or from another version. | Send it exactly as received, or start over without it. |
| `ContinuationTokenMismatch` | The continuation token was issued for another list, filter or order. | Keep the query the same while following a token, or start over without it. |
| `ContractMismatch` | The client and the Admiral are on different contract majors. | Update the side the answer names. |
| `Cooldown` | The usage of the account was read a short time ago. | Wait until NextEligibleUtc. |
| `CreateFailed` | The vessel could not be created. | Read the outcome message. |
| `CronNeverFires` | A standing order's cron expression never comes due. | Check the day of month and the month of the expression. |
| `Cycle` | The move would put an employee below itself. | Choose a manager outside its own team. |
| `DirectoryNotFound` | The directory does not exist. | Check the path. |
| `DisputeDecided` | A manager already decided the finding. | Follow the decision. |
| `DuplicateEntity` | A value that must be unique is already taken. | Choose another value. |
| `ElevationRequired` | The act needs fresh proof that its person is present. | Authenticate again and retry. A token cannot. |
| `EnforcementUnavailable` | This server cannot enforce usage selection. | Choose Observe or Disabled. |
| `EnvironmentOverride` | The usage selection policy comes from the environment and is read-only here. | Change the environment variables and restart. |
| `EvidenceRequired` | A self-initiated retune must cite records that exist and concern the employee. | Cite missions, stage outcomes, submissions or memories of the employee. |
| `FactoryResetIncomplete` | The factory reset stopped part way. Data.Deleted lists what was reset and Data.Failed the step that failed. | Stop Armada, delete what is left by hand, then start Armada. |
| `FactoryResetSqliteOnly` | Factory reset works on a SQLite database only. Nothing was deleted. | Drop and create the database with its own tools while Armada is stopped, then start Armada. |
| `FactoryResetWorkRunning` | A captain is working, so the factory reset deleted nothing. | Stop all captains, then reset again. |
| `FilterValueInvalid` | A filter of a list query has a value the list cannot read. | Send one of the values the message names. |
| `FolderCycle` | The move would put a folder of conversations into itself or its own branch. | Choose a folder outside its branch. |
| `FolderFull` | The folder would hold more than 1000 conversations. | Choose another folder, or take conversations out of it. |
| `FolderTooDeep` | Folders of conversations would be nested more than 5 levels deep. | Choose a folder nearer the top. |
| `Frozen` | A freeze holds the scope. Work that waits for the same reason carries this code too. | Wait for the release, and do not retry. |
| `GuardTripped` | A guard refused the act. The guard field names it, with the limit and how much is used. | Follow the row of that guard: wait, escalate or stop. |
| `HarborNotSupported` | Discovery on a Harbor is not supported. | Import on the Admiral host. |
| `HarborOwnerOnly` | Only the Harbor's owner or a server administrator may run a command on it. | Ask the Harbor's owner or a server administrator to probe it. |
| `HierarchyHasUnfinishedDescendants` | Missions below this one have not finished. | Finish or cancel them, or purge with cascade. |
| `HostDisabled` | The Harbor that holds the sign-in is disabled. | Enable it, or select another Harbor. |
| `HostUnavailable` | The Harbor that holds the sign-in is not connected. | Connect it, then retry. |
| `HostUnresolved` | No host is known for the sign-in of the captain. | Select a credential Harbor in the capture settings. |
| `HostedModeRefused` | The act is off while the Admiral runs in hosted mode. | Use the way the message names. |
| `IdempotencyConflict` | The key was used before with a different request. | Send a new key. |
| `InvalidExecutiveCaptains` | The captains for conversations and disputes hold an entry that cannot be saved. | Change the entry the message names. |
| `InvalidJsonValue` | A field of the JSON body has a value of the wrong type or range. | Fix the field Data names. |
| `InvalidRequest` | The import request lacks something or has a wrong value. | Fix the request. |
| `InvalidRuntimeLogins` | A runtime login setting has a wrong value. | Fix the field Data names. |
| `InvalidUsageSelection` | A number in the usage selection policy is not valid. | Fix the field Data names. |
| `InvalidWeathertopSettings` | The Weathertop address is not an absolute http or https URL. | Fix the address. |
| `LeaseHeld` | Another server is reading the usage of the account. | Wait, then read the latest usage. |
| `Locked` | A person locked the employee, or a field the change touches, against retuning. | Ask the person to unlock it, or leave that field alone. |
| `MalformedJson` | The body is not valid JSON. | Fix the syntax. |
| `ManagerNotFound` | The manager or successor named is not in the tenant, or the caller cannot see it. | Check the employee id. |
| `ManagerRetired` | The manager or successor named is retired. | Name an active employee. |
| `ManifestInvalid` | The organization manifest does not validate. Data.Errors names the line of each error. | Fix the lines named, preview again, then apply. |
| `MemoryNotAllowed` | The caller may not write or pin this note: a run writes only its own employee's notes, Team needs direct reports, Organization needs a root, and only a manager pins a note from untrusted content. | Write the note as its owner, or ask a manager above it to pin it. |
| `MemoryPinLimit` | The owner's pinned notes are at their limit in count or size. | Unpin a note, or shorten one, then pin again. Memory.PinnedNotesPerEmployee and Memory.PinnedBytesPerEmployee set the limit. |
| `MemoryPrivateConversation` | A turn of a private conversation never writes shared memory. | Write the note from a shared conversation or a mission. |
| `MemoryVersionConflict` | The note changed after you read it. | Read it again and apply your change to the version in Data.CurrentVersion. |
| `NoConversation` | ask_user was called by a run that is no turn of a conversation, such as a mission. | Use escalate to ask the manager. |
| `NoEmployeeForDuty` | The work asks for Research or Triage, and no employee that could be chosen has the duty, the built-in one included. Data.Duty names it. | Name an employee that has the duty, share one, or hire one. |
| `NoFittingDuty` | The employee has no duty that does what the request asks: work on a vessel needs a duty that runs missions, and a question needs a duty that runs turns. | Ask another employee, or ask a question without naming a vessel. |
| `NoLine` | The caller has no line to the employee it addressed. | Go through the common manager the answer names. |
| `NoMembers` | No captain uses the account whose usage was asked for. | Choose an account a captain uses. |
| `NotDirectReport` | Work can be assigned only to a direct report of the employee that assigns it. | Assign it to one of your direct reports, or ask your manager to assign it. |
| `NotExposed` | An outside caller addressed an employee that is not exposed to it. | Ask the owner of the employee. |
| `NotImportable` | The candidate is not a repository that can be imported. | Choose another directory. |
| `NotRetired` | Only a retired employee can be restored. | Check the employee. |
| `NotRevealable` | The Admiral holds no copy of the value. | Read it where the answer says it lives. |
| `NotSelected` | The candidate was not selected for the import. | Select it and import again. |
| `OutboundUrlRefused` | The address is private or otherwise not allowed. | Use an address the Admiral may call. |
| `OutsideRevealScope` | The personal token may not reveal this secret: its reveal scope does not name it. | Ask a tenant admin to add the secret to the token's reveal scope. |
| `PagingStyleMixed` | A list query combined ContinuationToken with Skip, or with BeforeSequence for the messages of a conversation. | Send one of them. |
| `PagingValueInvalid` | A paging number in the querystring of a list is not a whole number. | Send a whole number, or leave it out. |
| `PathMissing` | The directory was gone when the import ran. | Check the path and import again. |
| `PathNotAllowed` | The path is outside the allowed import roots. | Use an allowed root, or have it added. |
| `PathNotVisibleToAdmiral` | The Admiral cannot see the directory to import. | Use a path on the Admiral host. |
| `PayloadTooLarge` | The body posted to a trigger is larger than 256 KiB. | Send less, or send a link to the rest. |
| `PersonOnly` | Only a signed-in person may do it. | Stop. No token can do it unless its owner lent it that kind. |
| `PlanDoesNotFit` | The slices of the dispatch do not pass the plan validator or the fit check. Data.Report names the slice and the field of each finding. | Fix the slices named, or run preview_fit until the plan fits, then dispatch again. |
| `ProposalChanged` | The proposal asks for something else than when it was read: its tool or arguments changed, so the approval did not run. It still waits. | Read the proposal again, and approve or deny what it asks now. |
| `QuestionClosed` | The questions were answered, dismissed or superseded by a message before. | Read the conversation again. The first answer counts; write a message to add to it. |
| `QuestionOpen` | The conversation has open questions, and it holds one open set at a time. | End the turn. The person's answer starts the next one. |
| `RecoveryRevisionConflict` | The recovery state changed after it was read. | Read it again, then retry. |
| `ReleaseBlocked` | A release precondition does not hold. The answer names the condition. | Fix the condition named, or ask the person who can. |
| `RemoteNotWakeable` | A standing order or a trigger is aimed at a remote employee, whose agent holds no thread or wake in Armada. | Aim at the employee it reports to, which can assign it work, or assign the work yourself. |
| `RemoteUnavailable` | The agent behind a remote employee cannot be reached, or its changed Agent Card is not approved. Work that waits for the same reason carries this code too. | Retry later, or route the work to another employee. |
| `Removed` | The route, tool or command left in the release the answer names. | Use the replacement the answer names. |
| `Replayed` | The trigger already received a delivery with this signature or delivery id. | Nothing. The first delivery was taken; send a new delivery with a new signature. |
| `RetuneLimitReached` | The caller made as many retunes in the period as its authority allows. | Wait for the period to pass, or ask your manager. |
| `RevealScopeSuspended` | The admin who scoped the token to this secret is no longer an admin of the tenant. | Ask another tenant admin to confirm the scope by setting it again. |
| `RunEnded` | The run of the token is over. | Nothing. The run has no further acts. |
| `RuntimeLoginBusy` | Another operation on the login is running. | Wait for it to end, then retry. |
| `RuntimeLoginConflict` | The login conflicts with one that exists. | Read the message, then change the login. |
| `RuntimeLoginInUse` | Captains still use the login. | Move or delete those captains first. |
| `RuntimeLoginMismatch` | The login belongs to another runtime or host than the captain. | Choose a login that matches. |
| `RuntimeLoginOperationsUnavailable` | This server cannot run login operations. | Run them on the host that holds the login. |
| `RuntimeLoginUnavailable` | The host of the login cannot be reached. | Connect the Harbor and retry. |
| `RuntimeLoginUnsupportedOnHost` | The host of the login does not support the operation. | Update the Harbor, or use another host. |
| `ScheduleOutOfBounds` | A standing order's interval or cron schedule is outside the floor of 5 minutes and the ceiling of 7 days. | Change the interval or the cron expression as the message says. |
| `SecretInContent` | The redactor found a secret in an artifact. The rule that matched is named; nothing was stored. | Remove the secret and send it again. |
| `ServerAdminOnly` | The act concerns the whole server, and only a server administrator does it. The run of an employee is refused at once, and nothing waits for an approver. | Stop, and tell the person to ask a server administrator to run it. |
| `SettingsRevisionConflict` | The usage selection policy changed after it was read. | Read the settings again, then save. |
| `ShadowRun` | A shadow run called a tool that writes. A shadow run only reads and submits. | Put what you would have done in the result. |
| `ShadowUnsupported` | No captain that can run the employee can enforce a read-only run. | Add a captain whose runtime has a read-only mode, or use a trial. |
| `Stale` | What an approval was based on has moved. | Read the item again and answer the new one. |
| `StaleConcurrencyRevision` | The concurrency settings changed after they were read. | Read the settings again, then save. |
| `StorageLimitExceeded` | An artifact, its lineage, or the tenant's artifact or scratch storage would pass its size limit. | Remove something, or ask for a higher limit. |
| `SuccessorRequired` | The employee has direct reports and nobody to take them. | Name a successor. |
| `TenantLimitExceeded` | The tenant is at a limit of its entitlements. | Remove something, or ask for a higher limit. |
| `ThreadClosed` | The message thread is closed. | Start a new thread. |
| `TooDeep` | The organization tree would pass its depth limit. | Choose a manager nearer the root. |
| `TooManyFolders` | The person has 200 folders with the executive. | Delete a folder, or use one that exists. |
| `TooManyReports` | The manager has as many direct reports as one may have. | Choose another manager. |
| `TrialRequired` | The authority the retune rests on requires a trial. | Send the retune again with a trial or a shadow run. |
| `TrialRunning` | The employee already has a trial or a shadow run. | Wait for it to end, or stop it. |
| `TriggerDisabled` | The trigger is turned off. | Turn it on, or send to another trigger. |
| `UnknownArgument` | An MCP call sent an argument the tool does not have. | Remove it. Read the tool schema. |
| `UnknownFilter` | A list query named a filter that the list does not take. | Remove it. The answer names the filters the list takes. |
| `UnknownTemplateVariable` | A fleet action template names a variable that does not exist. | Use one of the variables Data lists. |
| `UsageSelectionUnavailable` | The server cannot save the usage selection policy now. | Retry later. |
| `VesselAlreadyExists` | A vessel already has this directory or remote URL. | Use that vessel. |
| `VesselCheckoutUnavailable` | No host has a checkout of the vessel for the act. | Connect a Harbor that has the checkout. |
| `WakeLimitReached` | The employee has as many one-time wakes waiting as it may (wakes.maxWaitingPerEmployee). | Cancel one that is no longer needed, or put two in one wake. |
| `WakeOutcomeRefused` | A wake reports one outcome, from the turn that holds it, and it already has one or another run holds it. | Do not report again; the wake has ended. |
| `WakeTimeOutOfBounds` | A one-time wake is asked for less than a minute or more than 30 days from now. | Give a later or an earlier time; use a standing order for something that repeats. |

## Waits

Why a mission or a voyage that was accepted has not started or finished yet. Nothing failed, and the work goes on when the
reason is gone.

| Code | When it is sent | What to do |
|---|---|---|
| `AllowanceExhausted` | The vendor allowance of every captain that could run the work is used up. | Wait for the reset, or add a captain on another login. |
| `AwaitingAmendment` | The work waits for a change to the plan. | Wait. It starts when the finding about the plan is answered. |
| `AwaitingAnswer` | The work waits for the answer to an escalation. | Answer the escalation. |
| `AwaitingDispatch` | Nothing blocks the mission. The next dispatch pass takes it. | Wait. It starts by itself. |
| `AwaitingLanding` | The work waits in the merge queue or for its pull request. | Merge the pull request, or wait. |
| `BackingOff` | The stage failed to start and waits before the next try. | Wait. It starts by itself. |
| `BranchHeld` | Another worktree on the host still has the branch. | Wait. If the summary names a path and not a dock that is being released, switch that worktree to another branch. |
| `BranchInUse` | Another mission works on the same branch. | Wait. It starts by itself. |
| `BroadScopeWaitingForVessel` | It is broad scope and other missions run on the vessel. | Wait. It starts by itself. |
| `CaptainConcurrencyLimit` | Every captain that may take it has no free slot. | Wait. It starts by itself. |
| `DependencyHandoffPending` | The stage before it finished and the handoff is being prepared. | Wait. It starts by itself. |
| `DependencyNotFinished` | The mission it depends on has not finished. | Wait. It starts by itself. |
| `DispatchParallelLimit` | The employee that dispatched the work already runs as much work as its Dispatch authority allows at once. | Wait. It starts when one of the employee's voyages or missions finishes, or raise the parallel limit. |
| `EndpointMissionLimit` | The endpoints that may take it are at their limit. | Wait. It starts by itself. |
| `EndpointUnavailable` | The endpoint is disabled, unhealthy or paused after failures. | Check the endpoint, or wait. |
| `GlobalMissionLimit` | The Admiral runs its limit of missions. | Wait. It starts by itself. |
| `HarborLacksRuntimeLogins` | The Harbor of the login is too old to use it. | Update the Harbor. |
| `HeldForReview` | The stage finished and a person has to review it. | Approve or deny the review. |
| `LandingFailed` | The work could not land. | Read the landing error and retry the landing. |
| `LandingInProgress` | The work is being tested or merged. | Wait. It starts by itself. |
| `LaunchFailing` | The captain could not be started. It is tried again after a backoff. | Read the reason on the mission and fix the host. |
| `LoginConcurrencyLimit` | The login runs its limit of missions. | Wait. It starts by itself. |
| `LoginInactive` | The login is drained or inactive. | Activate the login. |
| `LoginSignedOut` | The login of every captain that could run the work is signed out, expired or unreachable. | Sign the login in again, or verify it. |
| `NoCaptainInAllowedSet` | No captain the employee is allowed to use can take the work. | Restart the mission with a captain you choose, or dispatch it again after widening the allowed captains. |
| `NoCaptains` | No captain exists. | Create a captain. |
| `NoEligibleCaptain` | No captain may take the stage. | Add or free a captain that matches. |
| `NoIdleCaptain` | Every captain is busy. | Wait. It starts by itself. |
| `OverBudget` | The stage used its time budget. | Extend it, or stop it. |
| `ParentNotFinished` | Its parent mission has not finished. | Wait. It starts by itself. |
| `PausedForPerson` | The stage cannot go on without a person. | Read the reason on the stage and answer it. |
| `PlacementWaiting` | No host can take the work tree yet. | Connect a Harbor with what the mission needs, or wait. |
| `RecoveryPending` | The captain stopped and recovery will start the stage again. | Wait. It starts by itself. |
| `RuntimeMissionLimit` | The runtimes that may take it are at their limit. | Wait. It starts by itself. |
| `SliceOverlap` | Another unfinished slice touches the same files. | Wait. It starts by itself. |
| `SliceParallelLimit` | The plan runs its limit of slices. | Wait. It starts by itself. |
| `TenantConcurrencyLimit` | The tenant runs its limit of missions. | Wait. It starts by itself. |
| `TenantSuspended` | The tenant is suspended, inactive or being deleted. | Ask an administrator of the Admiral. |
| `Unknown` | The voyage is open and no rule explains why. | Report it. |
| `VesselBroadScopeMissionActive` | A broad-scope mission holds the vessel. | Wait. It starts by itself. |
| `VesselMisconfigured` | The vessel has the same directory as its local path and its working directory. | Fix the vessel. |
| `VesselMissing` | The mission has no vessel, or the vessel is gone. | Choose a vessel, or cancel the mission. |
| `VesselVoyageLimit` | The vessel runs its limit of voyages. | Wait. It starts by itself. |
| `VoyageMissionLimit` | The voyage runs its limit of missions. | Wait. It starts by itself. |
| `WaitingForApproval` | It waits for a person to answer, for example a stage that was stopped on a command prompt. Its work is kept. | Answer it in Needs You. |
| `WaitingForApprover` | The person who asked could not do the act, so it waits for somebody who can. | Ask one of the approvers the proposal names. |
| `WaitingForCapacity` | The stage waits for a free captain or slot. | Wait. It starts by itself. |
| `WaitingForVoyageWorkers` | It comes after other missions of the voyage that still run. | Wait. It starts by itself. |
| `WaitingOnDependency` | The stage waits for an earlier one. | Wait. It starts by itself. |

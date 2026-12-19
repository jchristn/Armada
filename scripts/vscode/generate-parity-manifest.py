#!/usr/bin/env python3
"""Generate src/Armada.VSCode/parity.json (archive/VSCODE_EXTENSION_PLAN.md section 6).

The manifest maps every surface the VS Code extension has to reach to its VS Code implementation:

- dashboard routes (AppRoutes.tsx), hub tabs, server-calling API functions (the TypeScript client's api/client.ts), WebSocket event types and
  Server-page settings fields, parsed by the TUI's parsers (scripts/tui/dashboard_surfaces.py, client_exports.py);
- the TUI's own extension entries (kind "tui", from src/Armada.Tui/parity.json);
- Harbor's tray menu commands and windows (kind "harbor", from HarborMenuCommandEnum.cs and the Window classes);
- the Helm CLI commands a VS Code user needs (kind "cli", plan section 5);
- VS Code-only features (kind "vscode", status "extension").

Each entry has a status (implemented, planned, not-applicable, extension), the VS Code surface that implements it
(`command:<id>`, `view:<id>` or `setting:<key>`, checked against package.json by the VsCode.Parity suite), the
milestone that delivers it, and notes. Existing entries keep their status, surface, milestone and notes (maintained
by hand); new surfaces are added as planned. Run after dashboard, Harbor or CLI changes:

  python3 scripts/vscode/generate-parity-manifest.py

Check mode (CI; writes nothing):

  python3 scripts/vscode/generate-parity-manifest.py --check

fails when the committed manifest differs from what the generator would write, when an entry has an unknown status,
when an implemented or extension entry names no surface, or when a not-applicable or extension entry has no notes.
Planned entries are allowed during the milestones; --forbid-planned (the release gate at milestone V8) fails on them.
"""
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "tui"))
from client_exports import ROOT, server_exports  # noqa: E402
from dashboard_surfaces import HUB_PAGES, events, read, routes, settings_fields, tabs  # noqa: E402

MANIFEST = os.path.join(ROOT, "src", "Armada.VSCode", "parity.json")
TUI_MANIFEST = os.path.join(ROOT, "src", "Armada.Tui", "parity.json")
HARBOR_MENU = os.path.join(ROOT, "src", "Armada.Core", "Hosting", "HarborMenuCommandEnum.cs")
HARBOR_DIR = os.path.join(ROOT, "src", "Armada.Harbor")
STATUSES = ["implemented", "planned", "not-applicable", "extension"]
KINDS = ["route", "tab", "api", "event", "setting", "tui", "harbor", "cli", "vscode"]

# The Helm CLI commands in scope for VS Code (plan section 5): only the entries a VS Code user needs.
CLI_COMMANDS = ["config init", "doctor", "go", "mcp install", "profile", "reset", "server", "watch"]

# Route prefix -> milestone (plan section 7). The longest matching prefix wins.
MILESTONES = {
    "/": "V1", "/inbox": "V1", "/missions": "V1", "/voyages": "V1", "/merge-queue": "V1", "/captains": "V1", "/docks": "V1",
    "/dispatch": "V1", "/evaluations": "V1", "/jobs": "V1",
    "/ask": "V2", "/backlog": "V2", "/objectives": "V2", "/planning": "V2", "/refinement": "V2",
    "/vessels": "V3", "/fleets": "V3", "/workspace": "V3",
    "/fleet-actions": "V4", "/blackbox": "V4", "/delivery": "V4", "/deployments": "V4", "/environments": "V4",
    "/releases": "V4", "/incidents": "V4", "/checks": "V4", "/runbooks": "V4",
    "/configuration": "V5", "/personas": "V5", "/pipelines": "V5", "/prompt-templates": "V5", "/playbooks": "V5",
    "/workflow-profiles": "V5", "/project-profiles": "V5", "/skills": "V5", "/model-endpoints": "V5", "/endpoints": "V5",
    "/organization": "V5", "/employees": "V5", "/memories": "V5", "/harbors": "V5", "/activity": "V5", "/history": "V5", "/requests": "V5", "/events": "V5",
    "/signals": "V5", "/api-explorer": "V5",
    "/server": "V6", "/storage": "V6", "/doctor": "V6", "/settings": "V6", "/admin": "V6", "/cli-permissions": "V6",
    "/setup": "V6", "/approvals": "V1", "/battery": "V1", "/dashboard": "V1", "/notifications": "V1",
}

# Calls the extension makes today, and the command or view that reaches each one.
IMPLEMENTED_API = {
    # Insights in an editor tab, and the lineages of the open workspace's missions (AG-9.17).
    **{name: "command:armada.insights.open" for name in (
        "getEmployeeRevisionEffect", "getInsightsA2a", "getInsightsAttention", "getInsightsCapacity", "getInsightsDefinitions", "getInsightsEscalations",
        "getInsightsFeedback", "getInsightsGuards", "getInsightsOrganization", "getInsightsPeople", "getInsightsPublishing", "getInsightsStatus", "getInsightsWakes")},
    "getInsightsCost": "command:armada.insights.cost",
    "exportInsights": "command:armada.insights.export",
    "exportInsightsJson": "command:armada.insights.export",
    "getLineageSummary": "command:armada.lineage.open",
    "enumerateLineageTimeline": "command:armada.lineage.open",
    # Work breakdown, work without a repository and artifacts (AG-6.27). The mission page and the editor show what a person
    # reads; what is set up (tool servers, envelopes, pipelines, scratch files, a slice's owner) is on the embedded
    # dashboard's pages.
    "getPlanFit": "command:armada.mission.open",
    "explainAssignment": "command:armada.mission.open",
    "enumerateArtifacts": "command:armada.artifact.open",
    "getArtifact": "command:armada.artifact.open",
    "downloadArtifact": "command:armada.artifact.open",
    **{name: "view:armadaNav" for name in (
        "listToolServers", "enumerateToolServers", "getToolServer", "grantToolServer",
        "listEmployeeToolGrants", "probeToolServer", "registerToolServer", "removeToolServer",
        "revokeToolServerGrant", "updateToolServer", "cleanScratchWorkspace", "enumerateScratchWorkspaces",
        "getScratchFile", "getScratchTree", "listScratchDirectory", "getScratchWorkspace", "listScratchWorkspaces", "saveScratchFile",
        "searchScratchWorkspace", "composePipeline", "suggestPipelines", "getEmployeeEnvelopes",
        "setEmployeeEnvelope", "setSliceTarget", "previewVesselScaffold", "scaffoldVessel", "uploadArtifact",
    )},
    # What reviewers found, as problems on their lines and as a document with its answers (AG-7.27).
    "enumerateFindings": "setting:armada.findings.showInProblems",
    "getFinding": "command:armada.findings.open",
    "getDispute": "command:armada.findings.open",
    "disposeFinding": "command:armada.findings.open",
    "verifyFinding": "command:armada.findings.open",
    "reopenFinding": "command:armada.findings.open",
    "sendMessage": "command:armada.employee.leaveMessage",
    # Missions, Feedback with its pages, and Server, Guards, which open in editor tabs from Manage.
    "answerEscalation": "view:armadaNav",
    "clearBudget": "view:armadaNav",
    "clearGuardLimit": "view:armadaNav",
    "decideDispute": "view:armadaNav",
    "dismissInboxNotices": "view:armadaNav",
    "enumerateBudgets": "view:armadaNav",
    "enumerateConsults": "view:armadaNav",
    "enumerateDisputes": "view:armadaNav",
    "enumerateEscalations": "view:armadaNav",
    "enumerateGuardEvents": "view:armadaNav",
    "enumerateMessageThreads": "view:armadaNav",
    "getConsult": "view:armadaNav",
    "getEffectiveGuards": "view:armadaNav",
    "getEscalation": "view:armadaNav",
    "getGuards": "view:armadaNav",
    "getMessageThread": "view:armadaNav",
    "passUpEscalation": "view:armadaNav",
    "setBudget": "view:armadaNav",
    "setGuardLimit": "view:armadaNav",
    "settleFreeze": "view:armadaNav",
    # The embedded Credentials tab (dashboard page); the extension itself also reveals a token.
    "createEnrollmentCode": "view:armadaNav",
    "createHarborCredential": "view:armadaNav",
    "createHarnessCredential": "view:armadaNav",
    "createProvisioningCredential": "view:armadaNav",
    "getCredentialApprovals": "view:armadaNav",
    "listReveals": "view:armadaNav",
    "revealCredential": "view:armadaNav",
    "rotateCredential": "view:armadaNav",
    "rotateCredentialsIssuedBeforeUpgrade": "view:armadaNav",
    "updateCredentialApprovals": "view:armadaNav", "signOut": "view:armadaNav",
    "enumerateBlackBox": "view:armadaFailures",
    "enumerateBlackBoxHotspots": "setting:armada.decorations.hotspotLimit",
    "getBlackBoxSection": "setting:armada.decorations.enabled",
    "getBlackBox": "command:armada.openBlackBox",
    "getMissionBlackBox": "command:armada.openBlackBox",
    "getVoyageBlackBox": "command:armada.openBlackBox",
    "getBlackBoxBrief": "command:armada.copyFixThis",
    "listBlackBoxNotes": "command:armada.openBlackBox",
    "addBlackBoxNote": "command:armada.addNote",
    "resolveBlackBox": "command:armada.resolveEntry",
    "runBlackBoxRecovery": "command:armada.runRecoveryPath",
    "getVesselBlackBoxDoctor": "command:armada.openBlackBox",
    "getBlackBoxTimeline": "command:armada.showBlackBoxTimeline",
    "listMissionBlackBoxEntries": "command:armada.compareBlackBoxAttempts",
    "diffBlackBoxEntries": "command:armada.compareBlackBoxAttempts",
    "enumerateBlackBoxResilienceGaps": "command:armada.showResilienceGaps",
    "previewMissionOverlap": "command:armada.previewMissionOverlap",
    # Employees and the organization (2.0.0).
    "getOrganizationTree": "view:armadaOrganization",
    "getOrganizationSubtree": "command:armada.employee.actions",
    "enumerateEmployees": "command:armada.employee.open",
    "getEmployee": "command:armada.employee.open",
    "getEmployeeByName": "command:armada.employee.open",
    "createEmployee": "command:armada.employee.create",
    "updateEmployee": "command:armada.employee.edit",
    "retireEmployee": "command:armada.employee.retire",
    "getEmployeeDuties": "command:armada.employee.actions",
    "enumerateEmployeeRevisions": "command:armada.employee.actions",
    "getEmployeeRevision": "command:armada.employee.actions",
    "rollbackEmployee": "command:armada.employee.actions",
    "previewEmployeePriorities": "command:armada.employee.actions",
    "previewEmployeePrompt": "command:armada.employee.actions",
    # Hiring, moving, retuning, trials and their requests in Needs You (AG-3.26).
    "hireEmployee": "command:armada.employee.hire",
    "previewHire": "command:armada.employee.hire",
    "enumerateEmployeeTemplates": "command:armada.employee.hire",
    "moveEmployee": "command:armada.employee.move",
    "previewMove": "command:armada.employee.move",
    "retuneEmployee": "command:armada.employee.retune",
    "previewRetune": "command:armada.employee.retune",
    "enumerateTrials": "command:armada.employee.trials",
    "stopTrial": "command:armada.employee.trials",
    "getOrganizationAdvice": "view:armadaOrganization",
    "getHireRequest": "command:armada.inbox.review",
    "approveHireRequest": "command:armada.inbox.review",
    "denyHireRequest": "command:armada.inbox.review",
    "findEmployees": "command:armada.organization.search",
    "previewRetire": "command:armada.employee.retire",
    "retireEmployeeWithReason": "command:armada.employee.retire",
    "restoreEmployee": "command:armada.employee.restore",
    "createAgentTask": "command:armada.employee.send",
    "getAgentTask": "command:armada.employee.send",
    # Briefs and reports, standing orders and wakes (AG-5.26).
    "enumerateReports": "view:armadaReports",
    "getReport": "command:armada.report.open",
    "enumerateStandingOrders": "view:armadaStandingOrders",
    "getStandingOrder": "command:armada.order.open",
    "pauseStandingOrder": "command:armada.order.pause",
    "resumeStandingOrder": "command:armada.order.resume",
    "wakeStandingOrder": "command:armada.order.wake",
    "enumerateWakes": "view:armadaStandingOrders",
    "getWake": "command:armada.wake.open",
    # One-time wakes, and when an employee wakes next (AG-16.11, AG-16.12).
    "scheduleWake": "command:armada.wake.schedule",
    "cancelWake": "command:armada.wake.cancel",
    "getNextWake": "command:armada.wake.next",
    # Phase 5 on the dashboard's pages: an order's form and revisions, triggers, notes, the desk and incoming of an
    # employee, and the notification settings.
    **{name: "view:armadaNav" for name in (
        "createStandingOrder", "updateStandingOrder", "enumerateStandingOrderRevisions", "getEmployeeDesk", "enumerateEmployeeInbox",
        "createTrigger", "deleteTrigger", "enumerateTriggerFires", "enumerateTriggers", "getTrigger", "getTriggerFire", "listTriggers", "testTrigger", "updateTrigger",
        "listEmployeeMemory", "createEmployeeNote", "getEmployeeNote", "updateEmployeeNote", "deleteEmployeeNote",
        "getDeliveryPreferences", "setDeliveryPreferences", "createNotificationEndpoint", "deleteNotificationEndpoint", "enumerateNotificationDeliveries",
        "enumerateNotificationEndpoints", "getNotificationEndpoint", "listNotificationEvents", "testNotificationEndpoint", "updateNotificationEndpoint")},
    # Releases (AG-8.32): followed, answered, repeated, stopped and withdrawn from the Releases view and Needs You.
    "getReleaseRun": "view:armadaReleases",
    "listPublishIntents": "view:armadaReleases",
    "getReleaseWorkflow": "command:armada.release.open",
    "listPropagations": "command:armada.release.open",
    "settlePropagation": "command:armada.release.settle",
    "getReleaseApproval": "command:armada.release.review",
    "approveRelease": "command:armada.release.approve",
    "rejectRelease": "command:armada.release.reject",
    "retryRelease": "command:armada.release.retry",
    "cancelRelease": "command:armada.release.cancel",
    "withdrawRelease": "command:armada.release.withdraw",
    "listRegistries": "command:armada.release.open",
    # Publishing on the dashboard's pages in Manage (AG-8.30): registries with their keys and tools, the vault with its
    # grants, starting a release, its record and its dependents. The extension's own webviews never hold a secret's value.
    **{name: "view:armadaNav" for name in (
        "abandonPublishIntent", "createRegistry", "createSecretReference", "deleteRegistry", "enumerateSecretGrants", "enumerateSecretUses",
        "getPropagation", "getRegistry", "getReleaseAudit", "grantSecret", "listToolchains", "openDependentUpdates", "previewRelease",
        "previewSecretGrant", "probeRegistry", "probeToolchains", "revokeSecretGrant", "startRelease", "updateRegistry",
        "deleteSecret", "enumerateSecrets", "getSecret", "updateSecret")},
    # A vessel's release settings and Ready To Publish, a fleet's dependencies, and the outward posts of Activity (AG-8.30).
    **{name: "view:armadaNav" for name in (
        "getVesselReleaseSettings", "updateVesselReleaseSettings", "getVesselRemoteProtection", "listFleetDependencies",
        "scanFleetDependencies", "listOutwardPosts")},
    # Called by dashboard pages, which open in editor tabs from Manage.
    "getStageSpeed": "view:armadaNav",
    "getCaptainStageSpeed": "view:armadaNav",
    "getVoyageBlockers": "view:armadaNav",
    # Organization, Templates, its library and an employee template's page, and the manifest dialogs of the Org Chart.
    "deleteEmployeeTemplate": "view:armadaNav",
    "enumerateEmployeeTemplateLibrary": "view:armadaNav",
    "importEmployeeTemplate": "view:armadaNav",
    "applyManifest": "view:armadaNav",
    "exportManifest": "view:armadaNav",
    "previewManifest": "view:armadaNav",
    # Slack and Teams: how they stand and the person's own account.
    **{name: "command:armada.chat.accounts" for name in ("enumerateChatConnections", "enumerateChatPeople", "createChatLinkCode", "unlinkChatPerson")},
    # The template a hire request names.
    "getEmployeeTemplate": "command:armada.inbox.review",
}

# Agents outside Armada (2.0.0, Phase 4): set up and watched somewhere other than the editor, with the reason.
_PEERS = "An administrator connects peers on the dashboard, with the CLI or over MCP; no step of it starts from code in the editor"
_REMOTE = "A remote employee is hired, announced and its Agent Card accepted on the dashboard, with the CLI or over MCP; the Organization view shows it and says who does its work"
_EXPOSURE = "Who may reach an employee from outside is set on the dashboard, with the CLI or over MCP; the Organization view shows the result"
_TASKS = "Tasks arrive from other agents and are followed on the dashboard, with the CLI or over MCP; a person sends work from the editor with armada.employee.send"
_LOCKS = "A person locks an employee against retuning with the CLI (armada employee lock and unlock); the editor retunes, and the Admiral refuses a locked employee with the reason"
_EVALUATION_SETS = "Administrator setup of what judges a retune, over the REST API and the SDKs; no client shows it, and the editor retunes with the set already in force"
_CHAT = "Slack and Teams are set up on the dashboard (armada.chat.accounts opens it), in the TUI or with the CLI (armada chat); the editor shows how a connection stands and links the person's own account"
_NOTICES = "An outbox that the onboarding portal reads and marks to send mail; not for a person"
_TEMPLATES = "A template is imported, read and deleted on the dashboard's Templates page, which opens from Manage; its definition is written in a file and imported, not edited in a form"
_MANIFESTS = "The Org Chart page in Manage exports, previews and applies a manifest; its history and revert are in the CLI (armada org revert) and over MCP"
_OBJECTIVE_VERSIONS = "A version that a person approves for a backlog item, over the REST API and the SDKs; a release asks for its version in Needs You, which the editor answers"
NOT_APPLICABLE_API = {
    **{name: _OBJECTIVE_VERSIONS for name in ("approveObjectiveVersion", "listObjectiveVersions", "revokeObjectiveVersion")},
    "getOutwardPost": "One post by id, for scripts and agents; the list of posts shows the same",
    "getPublishIntent": "One claim by id, for scripts and agents; a release's page shows the claims it holds",
    "getSecretGrant": "One grant by id, for scripts and agents; the vault lists the grants of a secret",
    "listReleaseApprovals": "Approvals come to the editor in Needs You, one by one; there is no separate list",
    "listSecretGrants": "The paged enumerateSecretGrants reads the same list",
    "listSecretUses": "The paged enumerateSecretUses reads the same list",
    "postOutward": "Writes where outsiders read, as a tool of an employee (post_outward); a person answers on GitHub itself",
    "proposeReleaseVersion": "Called by the employee that prepares a release (propose_release_version); a person picks any number when they approve",
    "revealSecret": "A secret's value never reaches a webview: the dashboard's vault page in the editor answers that it is shown in the browser only (secretGuard.ts)",
    "rotateMasterKey": "Replaces the vault's master key on the Admiral's own computer, with the CLI (armada secret rotate-key); never from an editor",
    "startReleaseWorkflow": "Called by Armada and by employees (start_release_workflow) once a version is approved; the release page shows the run",
    "attachArtifact": "Puts a stored artifact on another record, for scripts and agents; files are given to work where it is dispatched (uploadArtifact)",
    "deleteArtifact": "An artifact opens in a read-only editor tab; the person who stored it, or an administrator, deletes it on its page in the browser",
    "listArtifacts": "The paged enumerateArtifacts reads the same list",
    "previewPlanFit": "Checks a plan that is still being written, for scripts and agents; a submitted plan shows its fit on the mission page (getPlanFit)",
    "enumerateMessages": "A thread is read with its messages (getMessageThread); the list across threads is for scripts and agents",
    "getBudget": "The Guards page in Manage lists every budget with what is used (enumerateBudgets); reading one by id is for scripts and agents",
    "getLineageRetrospective": "A lineage's page says what it took from its summary (getLineageSummary), which has the same numbers and more",
    "getInsights": "Any view by its name, for scripts and agents; the Insights tab reads each view by its own call",
    "rollUpInsights": "Counts days again after a repair: an administrator's command in the CLI (armada insights rollup)",
    "setInsightsTimeZone": "One setting for the whole organization, which moves the days of every report; an administrator sets it on the dashboard or in the CLI",
    **{name: _LOCKS for name in ("getEmployeeLocks", "lockEmployee", "unlockEmployee")},
    **{name: _EVALUATION_SETS for name in ("approveEvaluationSet", "listEvaluationSets", "withdrawEvaluationSet")},
    **{name: _CHAT for name in ("createChatConnection", "updateChatConnection", "deleteChatConnection", "createChatLink", "updateChatLink", "deleteChatLink", "enumerateChatLinks", "testChatLink", "enumerateChatPosts", "checkChatChannel", "getChatManifest")},
    "getChatConnection": "armada.chat.accounts reads every connection in one list (enumerateChatConnections)",
    "getChatLink": "One channel by id, for scripts and agents; the dashboard, the TUI and the CLI list them",
    **{name: _NOTICES for name in ("enumerateAccountNotices", "markAccountNoticeSent")},
    **{name: _TEMPLATES for name in ("createEmployeeTemplate", "updateEmployeeTemplate", "getEmployeeTemplateLibraryEntry")},
    **{name: _MANIFESTS for name in ("enumerateManifestApplies", "getManifestApply", "revertManifest")},
    "enroll": "Turns an enrollment code into a credential for the CLI (armada token enroll) or another program; the extension signs in with a one-time code through armada.connect",
    "enumerateHireRequests": "Hire requests come to the editor in Needs You, where armada.inbox.review answers them; there is no separate list",
    "enumerateOrganizationAdvice": "The Organization view reads the advice of the whole tree in one call (getOrganizationAdvice); the paged list is for scripts and agents",
    "exportAgentActs": "A file for an audit, for scripts; Manage, Activity, Agent Acts shows the same acts",
    "getAgentAct": "Manage, Activity, Agent Acts lists the acts with the permission that allowed each; reading one by id is for scripts and agents",
    "getTrial": "armada.employee.trials lists the trials with their results, so no single trial is read",
    "startTrial": "armada.employee.retune starts a trial as part of the change it makes; this call starts one for an existing revision, which the TUI and the CLI (armada trial start) do",
    "previewStageResolution": "Says which employee a pipeline stage would go to; a tool for agents and scripts over MCP and the REST API",
    **{name: _PEERS for name in ("enumeratePeers", "getPeer", "registerPeer", "removePeer", "updatePeer")},
    **{name: _REMOTE for name in ("acceptAgentCard", "addRemoteEmployee", "getRemoteEmployee", "hireRemoteEmployee", "refreshRemoteAgentCard")},
    "announceRemoteAgent": "Called by the remote agent itself, not by a person",
    **{name: _EXPOSURE for name in ("setEmployeeExposure", "getEmployeeMcpTool", "offerEmployeeMcpTool", "withdrawEmployeeMcpTool", "listA2ASigningKeys", "rotateA2ASigningKey")},
    **{name: _TASKS for name in ("enumerateAgentTasks", "cancelAgentTask")},
}

# Dashboard surfaces of the organization, by kind and key: new entries are written as implemented. Its hub tabs
# (pages named Organization...) are in the Manage tree.
IMPLEMENTED_SURFACES = {
    ("route", "/findings/:id"): "command:armada.findings.open",
    ("route", "/insights"): "command:armada.insights.open",
    ("route", "/escalations/:id"): "view:armadaNav",
    ("route", "/chat/connections/new"): "view:armadaNav",
    ("route", "/chat/connections/:id"): "view:armadaNav",
    ("route", "/consults/:id"): "view:armadaNav",
    ("route", "/message-threads/:id"): "view:armadaNav",
    ("tab", "MissionsHub:feedback"): "view:armadaNav",
    ("route", "/organization"): "view:armadaNav",
    ("route", "/employees"): "view:armadaNav",
    ("route", "/employees/:id"): "command:armada.employee.open",
    ("route", "/employee-templates/:id"): "view:armadaNav",
    ("tab", "Activity:agent-acts"): "view:armadaNav",
    ("tab", "Activity:lineages"): "view:armadaNav",
    ("tab", "ServerHub:access"): "view:armadaNav",
    ("tab", "ServerHub:guards"): "view:armadaNav",
    # The TUI's own names for pages of Manage: Activity, Tasks and Organization, Peers.
    ("tui", "route:/agent-tasks"): "view:armadaNav",
    ("tui", "route:/peers"): "view:armadaNav",
    # The TUI's own addresses for what the dashboard shows inside another page (AG-5.24, AG-6.24).
    ("tui", "route:/artifacts"): "command:armada.artifact.open",
    ("tui", "route:/plans/:id"): "command:armada.mission.open",
    ("tui", "route:/reports"): "view:armadaReports",
    ("tui", "route:/reports/:id"): "command:armada.report.open",
    ("tui", "tab:OrganizationHub:reports"): "view:armadaReports",
    ("tui", "route:/standing-orders"): "view:armadaStandingOrders",
    ("tui", "route:/wakes"): "view:armadaStandingOrders",
    ("tui", "route:/triggers"): "view:armadaNav",
    ("tui", "route:/tool-servers"): "view:armadaNav",
    ("tui", "route:/registries"): "view:armadaNav",
    ("tui", "route:/vault"): "view:armadaNav",
    ("harbor", "menu:Changelog"): "command:armada.changelog",
    ("harbor", "menu:Community"): "command:armada.community",
    ("harbor", "menu:NeedsYou"): "view:armadaNeedsYou",
    ("route", "/standing-orders/:id"): "command:armada.order.open",
    ("route", "/wakes/:id"): "command:armada.wake.open",
    ("route", "/triggers/:id"): "view:armadaNav",
    ("tab", "ServerHub:notifications"): "view:armadaNav",
    # Retention settings of what standing orders, triggers, inboxes, notifications and reports leave behind.
    **{("setting", "settings.retention." + field): "view:armadaNav" for field in (
        "inboxItemRetentionDays", "notificationDeliveryRetentionDays", "reportArchiveAfterDays", "reportDeleteAfterDays",
        "triggerFireRetentionDays", "wakeRetentionDays")},
    ("route", "/artifacts/:id"): "command:armada.artifact.open",
    ("route", "/pipelines/compose"): "view:armadaNav",
    ("route", "/tool-servers/:id"): "view:armadaNav",
    ("route", "/workspace/scratch/:id"): "view:armadaNav",
    ("tab", "Configuration:tool-servers"): "view:armadaNav",
    ("event", "wake.changed"): "view:armadaStandingOrders",
    ("route", "/registries/:id"): "view:armadaNav",
    ("tab", "DeliveryHub:registries"): "view:armadaNav",
    ("event", "report.filed"): "view:armadaReports",
    ("event", "employee.changed"): "view:armadaOrganization",
    ("event", "mission.tiered_up"): "view:armadaNav",
}

# Harbor's dialogs for secrets that are kept on one computer.
HARBOR_WINDOW_NOTES = {
    "HarborSecretDialog": "A secret kept on this computer is typed into Harbor, whose store holds it; the extension never takes or shows a secret's value",
    "HarborReasonDialog": "Asks why Harbor shows a value that it keeps; the extension never shows one",
}

# Harbor menu commands that VS Code itself provides (editing, window management, appearance, quitting).
HARBOR_NOT_APPLICABLE = {
    "MinimizeWindow", "CloseWindow", "ZoomWindow", "BringAllToFront", "Undo", "Redo", "Cut", "Copy", "Paste", "SelectAll",
    "AppearanceSystem", "AppearanceLight", "AppearanceDark", "Quit",
}

# VS Code-only features.
VSCODE_EXTENSIONS = [
    ("connection-status-bar", "command:armada.showConnectionActions", "V0", "Status bar item with the connection state and target; opens a quick pick of connection actions"),
    ("failures-in-explorer", "setting:armada.failures.showInExplorer", "V0", "Optional copy of the Failures view in the Explorer (owner decision 4)"),
    ("fix-this-to-chat", "command:armada.sendFixThisToChat", "V0", "Hands the FIX THIS brief to the editor's chat with the brief attached"),
    ("conflict-decorations", "setting:armada.decorations.enabled", "V0", "File decorations for conflicted files and hotspot directories of the open repository's vessel"),
    ("send-to-employee", "command:armada.employee.send", "V5", "Sends a message with the lines selected in the editor to an employee, in a new conversation"),
]


def milestone(path):
    """The milestone of the longest route prefix that matches the path ("/" only matches itself)."""
    if path == "/":
        return MILESTONES["/"]
    best_prefix, best = "", ""
    for prefix, value in MILESTONES.items():
        if prefix == "/":
            continue
        if (path == prefix or path.startswith(prefix + "/") or path.startswith(prefix + "?")) and len(prefix) > len(best_prefix):
            best_prefix, best = prefix, value
    return best


def harbor_commands():
    members = re.findall(r"^\s*([A-Z][A-Za-z]+),?\s*$", read(HARBOR_MENU), re.M)
    if not members:
        raise SystemExit("vscode parity: no members found in HarborMenuCommandEnum.cs")
    return members


def harbor_windows():
    found = set()
    for dp, dn, fn in os.walk(HARBOR_DIR):
        dn[:] = [d for d in dn if d not in ("bin", "obj")]
        for f in fn:
            if f.endswith(".cs"):
                for m in re.finditer(r"\bclass\s+(\w+)\s*:\s*Window\b", read(os.path.join(dp, f))):
                    found.add(m.group(1))
    if not found:
        raise SystemExit("vscode parity: no Harbor Window classes found")
    return sorted(found)


def tui_extensions():
    doc = json.loads(read(TUI_MANIFEST))
    return [e for e in doc.get("entries", []) if e.get("status") == "extension"]


def build(old):
    entries = []

    def add(kind, key, status, surface="", stone="", notes=""):
        prev = old.get((kind, key))
        known = IMPLEMENTED_SURFACES.get((kind, key)) or ("view:armadaNav" if kind == "tab" and key.startswith(("Organization", "InsightsHub")) else "")
        if known and (not prev or prev["status"] == "planned"):
            entries.append({"kind": kind, "key": key, "status": "implemented", "surface": known, "milestone": stone, "notes": notes})
            return
        if kind == "api" and status == "implemented" and prev and prev["status"] in ("planned", "not-applicable"):
            prev = None
        if kind == "api" and status == "not-applicable" and prev and prev["status"] == "planned":
            prev = None
        if prev:
            entries.append(prev)
            return
        entries.append({"kind": kind, "key": key, "status": status, "surface": surface, "milestone": stone, "notes": notes})

    route_list, redirects = routes()
    for r in route_list:
        notes = "redirect to " + redirects[r] if r in redirects else ""
        if r == "/*":
            add("route", r, "not-applicable", "", "", "Browser catch-all that renders the dashboard's NotFound page; VS Code has no URL bar to mistype")
            continue
        if r == "/blackbox/:id":
            notes = "Partial today: the entry webview (armada.openBlackBox) has FIX THIS, recovery, resolve, notes, Ask, timeline and attempt diff, but not pin, download or Copy JSON"
        add("route", r, "planned", "", milestone(r), notes)
    for page, key, label in tabs():
        route, param = HUB_PAGES[page]
        notes = label
        if page == "MissionsHub" and key == "blackbox":
            notes = label + "; partial today: the Failures view lists open entries, without the fingerprint, hotspot, retention and storage sub-tabs"
        add("tab", page + ":" + key, "planned", "", milestone("/" + key) or milestone(route), notes)
    for area, name, kind, text in server_exports():
        if name in IMPLEMENTED_API:
            add("api", name, "implemented", IMPLEMENTED_API[name], "V0" if "BlackBox" in name or name == "previewMissionOverlap" else "V5", area)
        elif name in NOT_APPLICABLE_API:
            add("api", name, "not-applicable", "", "", NOT_APPLICABLE_API[name])
        else:
            add("api", name, "planned", "", "", area)
    for ev in events():
        add("event", ev, "planned", "", "V2" if ev.startswith(("conversation.", "turn.", "proposal.", "planning-session", "objective")) else "V1", "")
    for field in settings_fields():
        add("setting", field, "planned", "", "V6", "")
    for e in tui_extensions():
        key = e["kind"] + ":" + e["key"]
        add("tui", key, "planned", "", milestone(e["key"]) if e["kind"] == "route" else "", "TUI-only " + e["kind"] + ": " + e.get("notes", ""))
    for member in harbor_commands():
        if member in HARBOR_NOT_APPLICABLE:
            add("harbor", "menu:" + member, "not-applicable", "", "", "Editing, window, appearance and quit commands come from VS Code itself")
        else:
            add("harbor", "menu:" + member, "planned", "", "V7", "")
    for window in harbor_windows():
        if window == "HarborDialog":
            add("harbor", "window:" + window, "not-applicable", "", "", "Generic message dialog; VS Code notifications and modal dialogs replace it")
        elif window == "HarborSignInDialog":
            add("harbor", "window:" + window, "not-applicable", "", "", "Harbor's own sign-in; VS Code signs in with armada.connect")
        elif window in HARBOR_WINDOW_NOTES:
            add("harbor", "window:" + window, "not-applicable", "", "", HARBOR_WINDOW_NOTES[window])
        else:
            add("harbor", "window:" + window, "planned", "", "V7", "")
    for command in CLI_COMMANDS:
        add("cli", command, "planned", "", "V1" if command in ("go", "watch") else "V6", "")
    for key, surface, stone, notes in VSCODE_EXTENSIONS:
        add("vscode", key, "extension", surface, stone, notes)

    entries.sort(key=lambda e: (KINDS.index(e["kind"]), e["key"]))
    return entries


def problems_of(entries, rendered, forbid_planned):
    problems = []
    current = read(MANIFEST) if os.path.exists(MANIFEST) else ""
    if current != rendered:
        problems.append("src/Armada.VSCode/parity.json is out of date; run python3 scripts/vscode/generate-parity-manifest.py and commit it")
    for e in entries:
        if e["status"] not in STATUSES:
            problems.append("unknown status %s: %s %s" % (e["status"], e["kind"], e["key"]))
        if e["status"] in ("implemented", "extension") and not re.match(r"^(command|view|setting):\S+$", e.get("surface", "")):
            problems.append("%s entry without a command:, view: or setting: surface: %s %s" % (e["status"], e["kind"], e["key"]))
        if e["status"] in ("not-applicable", "extension") and not e.get("notes", "").strip():
            problems.append("%s entry without notes: %s %s" % (e["status"], e["kind"], e["key"]))
        if forbid_planned and e["status"] == "planned":
            problems.append("planned (not implemented): %s %s" % (e["kind"], e["key"]))
    return problems


def main():
    args = sys.argv[1:]
    check_only = "--check" in args
    forbid_planned = "--forbid-planned" in args
    old = {}
    if os.path.exists(MANIFEST):
        for e in json.loads(read(MANIFEST)).get("entries", []):
            old[(e["kind"], e["key"])] = e
    entries = build(old)
    doc = {
        "description": "Parity manifest of the VS Code extension (archive/VSCODE_EXTENSION_PLAN.md section 6). Generated by scripts/vscode/generate-parity-manifest.py; statuses, surfaces, milestones and notes are maintained by hand.",
        "statuses": STATUSES,
        "entries": entries,
    }
    rendered = json.dumps(doc, indent=2, ensure_ascii=True) + "\n"
    counts = {}
    for e in entries:
        counts.setdefault(e["kind"], {}).setdefault(e["status"], 0)
        counts[e["kind"]][e["status"]] += 1
    if check_only:
        problems = problems_of(entries, rendered, forbid_planned)
        for p in problems:
            print("parity: " + p, file=sys.stderr)
        if problems:
            print("vscode parity check failed (%d problem(s))" % len(problems), file=sys.stderr)
            return 1
        planned = sum(1 for e in entries if e["status"] == "planned")
        print("vscode parity check passed: %d entries, %d planned" % (len(entries), planned))
        return 0
    with open(MANIFEST, "w", encoding="utf-8", newline="\n") as f:
        f.write(rendered)
    print(json.dumps(counts))
    return 0


if __name__ == "__main__":
    sys.exit(main())

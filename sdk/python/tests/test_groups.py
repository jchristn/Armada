"""Every group of calls reaches an Admiral, and its answers read into their types."""

import asyncio
import importlib
import inspect
import io
import pkgutil
import shutil
import typing
from datetime import UTC, datetime, timedelta
from types import ModuleType, UnionType
from typing import Any

import pytest

from armada_client import ArmadaApiError, ArmadaClient, api, upload_artifact, upload_artifact_async
from armada_client.api.agent_cards import (
    get_employees_by_id_agent_card,
    get_employees_by_id_agent_card_lint,
    put_employees_by_id_agent_card,
)
from armada_client.api.artifacts import (
    delete_artifacts_by_id,
    get_artifacts_by_id,
    get_artifacts_by_id_content,
    post_artifacts_by_id_attachments,
)
from armada_client.api.backup import get_backup, post_restore
from armada_client.api.budgets import (
    delete_budgets_by_id,
    get_budgets_by_id,
    post_budgets,
    post_budgets_enumerate,
)
from armada_client.api.captain_selection import get_missions_by_id_captain_selection_history
from armada_client.api.desks_and_inboxes import get_employees_by_id_desk, post_employees_by_id_inbox_enumerate
from armada_client.api.employee_authority import post_employees_by_id_authority_enumerate
from armada_client.api.employee_memory import (
    delete_employees_by_id_memory_by_memory_id,
    get_employees_by_id_memory,
    get_employees_by_id_memory_by_memory_id,
    post_employees_by_id_memory,
    put_employees_by_id_memory_by_memory_id,
)
from armada_client.api.employee_templates import get_employee_templates_library_by_name
from armada_client.api.employee_tools import (
    delete_employees_by_id_mcp_tool,
    get_employees_by_id_mcp_tool,
    put_employees_by_id_mcp_tool,
)
from armada_client.api.employees import (
    get_employees_by_id_envelopes,
    get_employees_by_id_locks,
    post_employees,
    post_employees_by_id_retire_preview,
    post_employees_by_id_retune_preview,
    post_employees_enumerate,
    put_employees_by_id_envelopes,
)
from armada_client.api.executives import post_executives_enumerate
from armada_client.api.findings import post_findings_by_id_dispose, post_findings_enumerate
from armada_client.api.fleets import delete_fleets_by_id, post_fleets
from armada_client.api.guards import delete_guards_by_setting, get_guards, get_guards_effective, put_guards
from armada_client.api.handoff_artifacts import get_missions_by_id_handoff_artifacts
from armada_client.api.hiring import post_employees_hire_preview
from armada_client.api.inbox import get_inbox_preferences, put_inbox_preferences
from armada_client.api.insights import get_insights_attention, get_insights_definitions, get_insights_status
from armada_client.api.lineages import get_lineages_by_id_retrospective
from armada_client.api.messages import get_message_threads_by_id, post_messages
from armada_client.api.missions import post_missions
from armada_client.api.notification_endpoints import (
    delete_notification_endpoints_by_id,
    get_notification_endpoints_by_id,
    get_notification_endpoints_events,
    post_notification_endpoints,
    post_notification_endpoints_enumerate,
)
from armada_client.api.objectives import post_objectives
from armada_client.api.organization import get_organization_manifest, post_organization_manifest_apply_preview
from armada_client.api.outbound import get_outbound_allowed_networks, put_outbound_allowed_networks
from armada_client.api.plans import post_plans_fit_preview
from armada_client.api.publishing import (
    get_releases_by_id_audit,
    post_outward_posts,
    post_outward_posts_enumerate,
    post_propagations_enumerate,
    post_toolchains_probe,
)
from armada_client.api.remote_employees import get_remote_employees_by_id, post_remote_employees_announcements
from armada_client.api.reports_and_briefs import post_reports_enumerate
from armada_client.api.secrets import (
    delete_secrets_by_id,
    get_secrets_by_id,
    post_secrets,
    post_secrets_by_id_reveal,
)
from armada_client.api.stage_submissions import get_missions_by_id_submissions
from armada_client.api.synthetic_activity import post_activity_synthetic
from armada_client.api.team_connections import (
    delete_team_connections_by_id,
    get_team_connections_by_id,
    post_team_connections,
)
from armada_client.api.tool_servers import (
    delete_employees_by_id_tool_grants_by_server_id,
    delete_tool_servers_by_id,
    get_employees_by_id_tool_grants,
    get_tool_servers_by_id,
    post_employees_by_id_tool_grants,
    post_tool_servers,
    post_tool_servers_by_id_probe,
    put_tool_servers_by_id,
)
from armada_client.api.vessels import post_vessels_scaffold_preview
from armada_client.api.workspace import (
    get_workspace_vessels_by_vessel_id_file,
    get_workspace_vessels_by_vessel_id_tree,
    put_workspace_vessels_by_vessel_id_file,
)
from armada_client.models import (
    AgentCardDetail,
    AgentCardOverridesInput,
    AgentMessage,
    ArchitectPlanInput,
    ArchitectPlanMissionInput,
    ArtifactAttachmentKindEnum,
    ArtifactAttachRequest,
    Budget,
    BudgetActionEnum,
    BudgetEnumerateRequest,
    BudgetMeasureEnum,
    BudgetPeriodEnum,
    BudgetRequest,
    BudgetScopeEnum,
    BudgetStatus,
    DeliveryModeEnum,
    DeliveryPreferencesInput,
    DeliveryTierPreferenceInput,
    Desk,
    DutyEnum,
    Employee,
    EmployeeCreateRequest,
    EmployeeEnumerateRequest,
    EmployeeEnvelopeRequest,
    EmployeeEnvelopeView,
    EmployeeInboxEnumerateRequest,
    EmployeeLocks,
    EmployeeTool,
    EmployeeToolRequest,
    EnumerationQuery,
    ErrorCode,
    FindingDisposeRequest,
    FindingDispositionEnum,
    FindingEnumerateRequest,
    FindingSubjectKindEnum,
    Fleet,
    FleetInput,
    GuardEnum,
    GuardLimitScopeEnum,
    GuardSetRequest,
    HireOutcomeEnum,
    HireRequestInput,
    InboxTierEnum,
    LineageRetrospective,
    ManifestApplyRequest,
    Memory,
    MemoryNoteRequest,
    MemoryScopeEnum,
    MessageSendRequest,
    MessageThreadDetail,
    Mission,
    MissionInput,
    NotificationEndpointRequest,
    NotificationEndpointWriteResult,
    Objective,
    ObjectiveUpsertRequest,
    OutboundAllowedNetworkEntry,
    OutboundAllowedNetworksRequest,
    OutwardPostRequest,
    PlanFitPreviewRequest,
    PlanFitReport,
    RemoteAnnouncement,
    ReportEnumerateRequest,
    RetirePreview,
    RetireRequest,
    RetunePreview,
    RetuneRequest,
    RevealRequest,
    Secret,
    SecretKindEnum,
    SecretWriteRequest,
    SliceEstimateInput,
    SliceFitResultEnum,
    SyntheticActivityRequest,
    TeamConnection,
    TeamConnectionRequest,
    ToolGrantRequest,
    ToolServerEffectClassEnum,
    ToolServerHealthEnum,
    ToolServerRequest,
    ToolServerTransportEnum,
    UsageQueryInput,
    Vessel,
    VesselScaffoldOutcomeEnum,
    VesselScaffoldRequestInput,
    WorkspaceKindEnum,
    WorkspaceSaveRequest,
)
from armada_client.types import File, Unset

from .conftest import PASSWORD

NOW = datetime.now(UTC).replace(microsecond=0)

# Lists that refuse an empty query.
BODIES: dict[str, Any] = {
    "post_usage_missions_enumerate": UsageQueryInput(provider="Anthropic", from_utc=NOW - timedelta(days=1), to_utc=NOW)
}

# Calls that run Mux on the machine of the Admiral, which says so when Mux is not installed there.
NEED_MUX = {"get_runtimes_mux_endpoints", "post_runtimes_mux_endpoints_enumerate"}

# Groups in which every call needs something to exist first. Each has a test below.
TESTED_ALONE = {
    "agent_cards",
    "captain_selection",
    "desks_and_inboxes",
    "employee_authority",
    "employee_tools",
    "employee_memory",
    "handoff_artifacts",
    "remote_employees",
    "plans",
    "stage_submissions",
    "synthetic_activity",
    "workspace",
}


def text(value: str | Unset | None) -> str:
    """The value of a field the answer always fills."""
    assert isinstance(value, str)
    return value


def modules() -> list[ModuleType]:
    found = [m.name for m in pkgutil.walk_packages(api.__path__, api.__name__ + ".") if not m.ispkg]
    return [importlib.import_module(name) for name in found]


def name_of(module: ModuleType) -> str:
    return module.__name__.split(".")[-1]


def group_of(module: ModuleType) -> str:
    return module.__name__.split(".")[-2]


def types_in(hint: Any) -> tuple[type, ...]:
    """The classes a type hint allows."""
    options = typing.get_args(hint) if typing.get_origin(hint) in (typing.Union, UnionType) else (hint,)
    return tuple(typing.get_origin(option) or option for option in options)


def arguments_of(module: ModuleType) -> dict[str, Any] | None:
    """The arguments of a call that reads and needs to know nothing: a GET, or a list. None for every other call."""
    parameters = inspect.signature(module.sync).parameters
    needed = {p.name for p in parameters.values() if p.default is inspect.Parameter.empty} - {"client"}
    name = name_of(module)
    if name.startswith("get_") and not needed:
        return {}
    if name.startswith("post_") and name.endswith("_enumerate") and needed <= {"body"}:
        kind = next(k for k in types_in(typing.get_type_hints(module.sync)["body"]) if hasattr(k, "from_dict"))
        return {"body": BODIES.get(name) or kind()}
    return None


READS = [(module, arguments) for module in modules() if (arguments := arguments_of(module)) is not None]


@pytest.mark.parametrize(("module", "arguments"), READS, ids=[name_of(module) for module, _ in READS])
def test_read(client: ArmadaClient, module: ModuleType, arguments: dict[str, Any]) -> None:
    if name_of(module) in NEED_MUX and shutil.which("mux") is None:
        with pytest.raises(ArmadaApiError, match="mux could not be started") as caught:
            module.sync(client=client, **arguments)
        assert caught.value.status == 400
        return
    answer = module.sync(client=client, **arguments)
    assert isinstance(answer, types_in(typing.get_type_hints(module.sync)["return"]))


def test_every_group_is_called() -> None:
    """A group in which no call can be made without preparation needs a test of its own, named in TESTED_ALONE."""
    assert {group_of(m) for m in modules()} - {group_of(m) for m, _ in READS} == TESTED_ALONE


def test_asynchronous_calls(client: ArmadaClient) -> None:
    async def read() -> list[Any]:
        calls = [m for m, a in READS if not a and group_of(m) in ("fleets", "vessels", "captains", "status")]
        async with client:
            return await asyncio.gather(*(m.asyncio(client=client) for m in calls))

    assert len(asyncio.run(read())) > 5


def test_a_call_without_an_answer(client: ArmadaClient) -> None:
    fleet = post_fleets.sync(client=client, body=FleetInput(name="sdk-short-lived"))
    assert isinstance(fleet, Fleet)
    delete_fleets_by_id.sync(fleet.id, client=client)
    with pytest.raises(ArmadaApiError) as caught:
        delete_fleets_by_id.sync(fleet.id, client=client)
    assert caught.value.status == 404


def test_files_are_bytes(client: ArmadaClient) -> None:
    client.elevate(PASSWORD)
    assert get_backup.sync(client=client).payload.read(2) == b"PK"
    client.elevate(PASSWORD)
    with pytest.raises(ArmadaApiError) as caught:
        post_restore.sync(client=client, body=File(payload=io.BytesIO(b"not an archive")))
    assert caught.value.status == 400


def test_mission_groups(client: ArmadaClient, vessel: Vessel) -> None:
    """captain_selection, handoff_artifacts and stage_submissions: what is kept about one mission."""
    mission = post_missions.sync(
        client=client, body=MissionInput(title="Read me", description="Nothing to do.", vessel_id=vessel.id)
    )
    assert isinstance(mission, Mission)
    assert get_missions_by_id_captain_selection_history.sync(mission.id, client=client).total_records >= 0
    assert get_missions_by_id_handoff_artifacts.sync(mission.id, client=client).objects == []
    assert get_missions_by_id_submissions.sync(mission.id, client=client) is not None


def test_budgets(client: ArmadaClient) -> None:
    """A person sets a budget, changes it, reads it and clears it."""

    def wanted(limit: float) -> BudgetRequest:
        return BudgetRequest(
            scope=BudgetScopeEnum.TENANT,
            measure=BudgetMeasureEnum.TOKENS,
            period=BudgetPeriodEnum.MONTH,
            limit=limit,
            action=BudgetActionEnum.WARN,
        )

    client.elevate(PASSWORD)
    budget = post_budgets.sync(client=client, body=wanted(1_000_000_000))
    assert isinstance(budget, Budget)
    status = budget.status
    assert isinstance(status, BudgetStatus)
    assert status.reached is False
    client.elevate(PASSWORD)
    changed = post_budgets.sync(client=client, body=wanted(2_000_000_000))
    assert isinstance(changed, Budget)
    assert (changed.id, changed.limit) == (budget.id, 2_000_000_000)
    listed = post_budgets_enumerate.sync(client=client, body=BudgetEnumerateRequest(scope=BudgetScopeEnum.TENANT))
    assert [b.id for b in listed.objects] == [budget.id]
    client.elevate(PASSWORD)
    assert delete_budgets_by_id.sync(budget.id, client=client).id == budget.id
    with pytest.raises(ArmadaApiError) as caught:
        get_budgets_by_id.sync(budget.id, client=client)
    assert caught.value.status == 404


def test_retrospective(client: ArmadaClient, vessel: Vessel) -> None:
    """What an open lineage took so far."""
    mission = post_missions.sync(
        client=client, body=MissionInput(title="Count me", description="Nothing to do.", vessel_id=vessel.id)
    )
    assert isinstance(mission, Mission)
    retrospective = get_lineages_by_id_retrospective.sync(text(mission.lineage_id), client=client)
    assert isinstance(retrospective, LineageRetrospective)
    assert (retrospective.final, retrospective.missions) == (False, 1)
    assert (retrospective.findings.recorded, retrospective.findings.total) == (True, 0)


def test_employee_authority(client: ArmadaClient) -> None:
    employee = post_employees_enumerate.sync(client=client, body=EmployeeEnumerateRequest()).objects[0]
    items = post_employees_by_id_authority_enumerate.sync(employee.id, client=client, body=EnumerationQuery())
    assert items.total_records >= 0


def test_retune_and_retire_previews(client: ArmadaClient) -> None:
    """Previews change nothing and read into their types; a built-in employee is refused, not failed."""
    employee = post_employees_enumerate.sync(client=client, body=EmployeeEnumerateRequest()).objects[0]
    preview = post_employees_by_id_retune_preview.sync(
        employee.id, client=client, body=RetuneRequest(instructions="Be brief.")
    )
    assert isinstance(preview, RetunePreview)
    assert preview.employee_id == employee.id
    assert isinstance(
        post_employees_by_id_retire_preview.sync(employee.id, client=client, body=RetireRequest()), RetirePreview
    )
    assert isinstance(get_employees_by_id_locks.sync(employee.id, client=client), EmployeeLocks)


def test_envelopes_and_plan_fit(client: ArmadaClient) -> None:
    """A slice over its employee's envelope does not fit, and the finding names the slice and the field."""
    employee = post_employees.sync(client=client, body=EmployeeCreateRequest(name="Sliced", duties=[DutyEnum.BUILD]))
    view = put_employees_by_id_envelopes.sync(
        text(employee.id), client=client, body=EmployeeEnvelopeRequest(duty=DutyEnum.BUILD, max_files=3)
    )
    assert isinstance(view, EmployeeEnvelopeView)
    assert get_employees_by_id_envelopes.sync(text(employee.id), client=client).configured[0].max_files == 3
    mission = ArchitectPlanMissionInput(
        title="Big", description="Too many files", employee="Sliced", estimate=SliceEstimateInput(files=9)
    )
    plan = ArchitectPlanInput(contract_version=5, missions=[mission])
    report = post_plans_fit_preview.sync(client=client, body=PlanFitPreviewRequest(plan=plan))
    assert isinstance(report, PlanFitReport)
    assert not report.fits
    assert report.slices[0].result == SliceFitResultEnum.TOO_LARGE
    assert "missions[1].estimate" in [finding.field for finding in report.findings]


def test_objectives(client: ArmadaClient) -> None:
    objective = post_objectives.sync(client=client, body=ObjectiveUpsertRequest(title="From the SDK"))
    assert isinstance(objective, Objective)
    assert objective.conversation_ids == []


def test_executive_authority(client: ArmadaClient) -> None:
    executive = post_executives_enumerate.sync(client=client).objects[0]
    assert post_employees_by_id_authority_enumerate.sync(executive.id, client=client).total_records >= 0


def test_synthetic_activity(client: ArmadaClient) -> None:
    request = SyntheticActivityRequest(batch_id="sdk", days=1, density=0.1, entropy=0.1, seed=1, to_utc=NOW)
    assert post_activity_synthetic.sync(client=client, body=request) is not None


def test_workspace(client: ArmadaClient, vessel: Vessel) -> None:
    tree = get_workspace_vessels_by_vessel_id_tree.sync(vessel.id, client=client)
    assert tree.entries
    saved = WorkspaceSaveRequest(path="sdk notes.txt", content="written by the SDK\n")
    put_workspace_vessels_by_vessel_id_file.sync(vessel.id, client=client, body=saved)
    read = get_workspace_vessels_by_vessel_id_file.sync(vessel.id, client=client, path="sdk notes.txt")
    assert read.content == "written by the SDK\n"


def test_agent_cards(client: ArmadaClient) -> None:
    employee = post_employees_enumerate.sync(client=client, body=EmployeeEnumerateRequest()).objects[0]
    detail = get_employees_by_id_agent_card.sync(employee.id, client=client)
    assert isinstance(detail, AgentCardDetail)
    assert detail.card.name == employee.name
    assert detail.handle
    changed = put_employees_by_id_agent_card.sync(
        employee.id, client=client, body=AgentCardOverridesInput(description="Written by the SDK test")
    )
    assert changed.card.description == "Written by the SDK test"
    assert get_employees_by_id_agent_card_lint.sync(employee.id, client=client).limit_bytes > 0
    put_employees_by_id_agent_card.sync(employee.id, client=client, body=AgentCardOverridesInput())


def test_team_connections(client: ArmadaClient) -> None:
    first = post_employees.sync(client=client, body=EmployeeCreateRequest(name="SDK team one", duties=[DutyEnum.BUILD]))
    second = post_employees.sync(
        client=client, body=EmployeeCreateRequest(name="SDK team two", duties=[DutyEnum.JUDGE])
    )
    connection = post_team_connections.sync(
        client=client, body=TeamConnectionRequest(first_employee_id=first.id, second_employee_id=second.id)
    )
    assert isinstance(connection, TeamConnection)
    assert connection.id.startswith("tcn_")
    assert get_team_connections_by_id.sync(connection.id, client=client).id == connection.id
    delete_team_connections_by_id.sync(connection.id, client=client)


def test_secrets(client: ArmadaClient) -> None:
    value = "sdk-secret-value-0123456789"
    client.elevate(PASSWORD)
    secret = post_secrets.sync(
        client=client, body=SecretWriteRequest(name="sdk-secret", kind=SecretKindEnum.TOKEN, value=value)
    )
    assert isinstance(secret, Secret)
    assert secret.id.startswith("sec_")
    assert secret.has_value
    read = get_secrets_by_id.sync(secret.id, client=client)
    assert value not in str(read.to_dict())
    client.elevate(PASSWORD)
    revealed = post_secrets_by_id_reveal.sync(secret.id, client=client, body=RevealRequest(reason="SDK test"))
    assert revealed.value == value
    delete_secrets_by_id.sync(secret.id, client=client)
    with pytest.raises(ArmadaApiError) as caught:
        get_secrets_by_id.sync(secret.id, client=client)
    assert caught.value.status == 404


def test_tool_servers(client: ArmadaClient) -> None:
    client.elevate(PASSWORD)
    server = post_tool_servers.sync(
        client=client,
        body=ToolServerRequest(
            name="sdk-tools",
            transport=ToolServerTransportEnum.STDIO,
            command="sdk-tool-server-that-is-not-installed",
            effect_class=ToolServerEffectClassEnum.READ_ONLY,
        ),
    )
    assert text(server.id).startswith("tls_")
    changed = put_tool_servers_by_id.sync(
        text(server.id), client=client, body=ToolServerRequest(allowed_tools=["search"])
    )
    assert changed.allowed_tools == ["search"]
    employee = post_employees.sync(client=client, body=EmployeeCreateRequest(name="SDK tool user"))
    grant = post_employees_by_id_tool_grants.sync(
        text(employee.id), client=client, body=ToolGrantRequest(tool_server_id="sdk-tools")
    )
    assert grant.tool_server_name == "sdk-tools"
    assert len(get_employees_by_id_tool_grants.sync(text(employee.id), client=client).grants) == 1
    delete_employees_by_id_tool_grants_by_server_id.sync(text(employee.id), text(server.id), client=client)
    probe = post_tool_servers_by_id_probe.sync(text(server.id), client=client)
    assert probe.health == ToolServerHealthEnum.UNHEALTHY
    delete_tool_servers_by_id.sync(text(server.id), client=client)
    with pytest.raises(ArmadaApiError) as caught:
        get_tool_servers_by_id.sync(text(server.id), client=client)
    assert caught.value.status == 404


def test_outbound_allowed_networks(client: ArmadaClient) -> None:
    networks = put_outbound_allowed_networks.sync(
        client=client,
        body=OutboundAllowedNetworksRequest(
            networks=[OutboundAllowedNetworkEntry(network="10.30.0.0/16", reason="SDK")]
        ),
    )
    assert [n.network for n in networks.networks] == ["10.30.0.0/16"]
    assert get_outbound_allowed_networks.sync(client=client).networks[0].reason == "SDK"


def test_new_repository(client: ArmadaClient) -> None:
    preview = post_vessels_scaffold_preview.sync(
        client=client, body=VesselScaffoldRequestInput(name="sdk-new", account="sdk", fleet_id="flt_missing")
    )
    assert preview.outcome == VesselScaffoldOutcomeEnum.REFUSED
    assert any("Fleet not found" in problem for problem in preview.problems)


def test_hiring(client: ArmadaClient) -> None:
    entry = get_employee_templates_library_by_name.sync("qa-engineer", client=client)
    assert isinstance(entry.markdown, str)
    assert entry.markdown.startswith("---")
    preview = post_employees_hire_preview.sync(
        client=client, body=HireRequestInput(name="SDK Tester", template_id="etp_builtin_test")
    )
    assert preview.outcome == HireOutcomeEnum.HIRED
    assert preview.employee.name == "SDK Tester"


def test_guards(client: ArmadaClient) -> None:
    client.elevate(PASSWORD)
    stored = put_guards.sync(client=client, body=GuardSetRequest(setting="lineageWork", limit=150))
    assert (stored.scope, stored.limit) == (GuardLimitScopeEnum.TENANT, 150)
    assert [limit.setting for limit in get_guards.sync(client=client).set_] == ["lineageWork"]
    answer = get_guards_effective.sync(client=client, guard="LineageWork")
    assert answer.guards[0].guard == GuardEnum.LINEAGE_WORK
    assert answer.guards[0].limits[0].limit == 150
    client.elevate(PASSWORD)
    assert delete_guards_by_setting.sync("lineageWork", client=client).limit == 200


def test_manifests(client: ArmadaClient) -> None:
    post_employees.sync(client=client, body=EmployeeCreateRequest(name="SDK manifest worker", duties=[DutyEnum.BUILD]))
    exported = get_organization_manifest.sync(client=client)
    assert exported.api_version
    assert "SDK manifest worker" in exported.text
    plan = post_organization_manifest_apply_preview.sync(
        client=client, body=ManifestApplyRequest(manifest=exported.text)
    )
    assert plan.valid, [e.to_dict() for e in plan.errors]
    assert not plan.widens_authority
    broken = post_organization_manifest_apply_preview.sync(
        client=client, body=ManifestApplyRequest(manifest="apiVersion: [unclosed")
    )
    assert not broken.valid
    assert broken.errors


def test_messages(client: ArmadaClient) -> None:
    reader = post_employees.sync(client=client, body=EmployeeCreateRequest(name="SDK reader", duties=[DutyEnum.BUILD]))
    sent = post_messages.sync(client=client, body=MessageSendRequest(to=[text(reader.id)], body="Hold the release."))
    assert isinstance(sent, AgentMessage)
    assert sent.recipients[0].employee_id == reader.id
    detail = get_message_threads_by_id.sync(sent.message_thread_id, client=client)
    assert isinstance(detail, MessageThreadDetail)
    assert [message.body_text for message in detail.messages] == ["Hold the release."]


def test_findings(client: ArmadaClient) -> None:
    page = post_findings_enumerate.sync(
        client=client, body=FindingEnumerateRequest(subject_kind=FindingSubjectKindEnum.PLAN, unsettled_only=True)
    )
    assert all(finding.subject_kind == FindingSubjectKindEnum.PLAN for finding in page.objects)
    answer = FindingDisposeRequest(disposition=FindingDispositionEnum.FIXED, commit_hash="1234567")
    with pytest.raises(ArmadaApiError) as caught:
        post_findings_by_id_dispose.sync("fnd_missing", client=client, body=answer)
    assert caught.value.status == 404


def test_publishing(client: ArmadaClient) -> None:
    assert post_propagations_enumerate.sync(client=client).total_records == 0
    assert post_outward_posts_enumerate.sync(client=client).total_records == 0
    assert any(tool.host_id == "admiral" for tool in post_toolchains_probe.sync(client=client).objects)
    with pytest.raises(ArmadaApiError) as missing:
        get_releases_by_id_audit.sync("rel_none", client=client)
    assert missing.value.status == 404
    with pytest.raises(ArmadaApiError) as refused:
        post_outward_posts.sync(client=client, body=OutwardPostRequest(text="nowhere"))
    assert refused.value.status == 400


def test_employee_tools(client: ArmadaClient) -> None:
    """Only an employee that takes questions can be a tool, such as an executive."""
    builder = post_employees.sync(client=client, body=EmployeeCreateRequest(name="SDK tool", duties=[DutyEnum.JUDGE]))
    with pytest.raises(ArmadaApiError, match="takes no questions") as refused:
        put_employees_by_id_mcp_tool.sync(
            text(builder.id), client=client, body=EmployeeToolRequest(tool_name="ask_sdk_tool")
        )
    assert refused.value.status == 400
    employee = post_executives_enumerate.sync(client=client).objects[0]
    tool = put_employees_by_id_mcp_tool.sync(
        text(employee.id), client=client, body=EmployeeToolRequest(tool_name="ask_sdk_tool")
    )
    assert isinstance(tool, EmployeeTool)
    assert get_employees_by_id_mcp_tool.sync(text(employee.id), client=client).tool_name == "ask_sdk_tool"
    assert delete_employees_by_id_mcp_tool.sync(text(employee.id), client=client).withdrawn
    with pytest.raises(ArmadaApiError) as caught:
        get_employees_by_id_mcp_tool.sync(text(employee.id), client=client)
    assert caught.value.status == 404


def test_remote_employees(client: ArmadaClient) -> None:
    """Adding one needs an agent outside Armada; Services.RemoteEmployees covers that with a stand-in agent."""
    employee = post_employees.sync(
        client=client, body=EmployeeCreateRequest(name="SDK not remote", duties=[DutyEnum.JUDGE])
    )
    with pytest.raises(ArmadaApiError) as caught:
        get_remote_employees_by_id.sync(text(employee.id), client=client)
    assert caught.value.status == 404
    with pytest.raises(ArmadaApiError) as refused:
        post_remote_employees_announcements.sync(
            client=client, body=RemoteAnnouncement(card_url="https://agent.example.com")
        )
    assert refused.value.status == 401


def test_artifacts(client: ArmadaClient) -> None:
    content = b"\x89PNG\r\n\x00\xff--"
    stored = upload_artifact(client, "chart.png", io.BytesIO(content), retention_days=3)
    assert stored.id.startswith("atf_")
    assert (stored.media_type, stored.size_bytes) == ("image/png", len(content))
    assert get_artifacts_by_id_content.sync(stored.id, client=client).payload.read() == content
    mission = post_missions.sync(
        client=client,
        body=MissionInput(
            title="Read the chart", description="Nothing to do.", workspace_kind=WorkspaceKindEnum.SCRATCH
        ),
    )
    assert isinstance(mission, Mission)
    assert mission.workspace_kind == WorkspaceKindEnum.SCRATCH
    assert not mission.vessel_id
    attach = ArtifactAttachRequest(kind=ArtifactAttachmentKindEnum.MISSION, target_id=mission.id)
    post_artifacts_by_id_attachments.sync(stored.id, client=client, body=attach)
    attached = get_artifacts_by_id.sync(stored.id, client=client).attachments
    assert attached
    assert [a.target_id for a in attached] == [mission.id]
    delete_artifacts_by_id.sync(stored.id, client=client)


def test_an_artifact_with_a_credential_is_refused(client: ArmadaClient) -> None:
    secret = "ghp_" + "a" * 18 + "B" * 18

    async def upload() -> None:
        async with client:
            await upload_artifact_async(client, "log.txt", b"token " + secret.encode())

    with pytest.raises(ArmadaApiError) as caught:
        asyncio.run(upload())
    assert caught.value.code == ErrorCode.SECRET_IN_CONTENT
    assert secret not in str(caught.value)


def test_employee_memory(client: ArmadaClient) -> None:
    lead = post_employees.sync(
        client=client, body=EmployeeCreateRequest(name="SDK memory lead", duties=[DutyEnum.BUILD])
    )
    assert isinstance(lead, Employee)
    note = post_employees_by_id_memory.sync(
        lead.id, client=client, body=MemoryNoteRequest(content="Run the linter first", key="lint", pinned=True)
    )
    assert isinstance(note, Memory)
    assert note.id.startswith("mem_")
    assert note.memory_scope == MemoryScopeEnum.EMPLOYEE
    assert note.employee_id == lead.id
    page = get_employees_by_id_memory.sync(lead.id, client=client, pinned=True)
    assert [m.id for m in page.objects] == [note.id]
    changed = put_employees_by_id_memory_by_memory_id.sync(
        lead.id,
        note.id,
        client=client,
        body=MemoryNoteRequest(content="Run the linter and tests", expected_version=note.version),
    )
    assert changed.version == note.version + 1
    with pytest.raises(ArmadaApiError) as stale:
        put_employees_by_id_memory_by_memory_id.sync(
            lead.id, note.id, client=client, body=MemoryNoteRequest(content="late", expected_version=note.version)
        )
    assert stale.value.status == 409
    assert (
        get_employees_by_id_memory_by_memory_id.sync(lead.id, note.id, client=client).content
        == "Run the linter and tests"
    )
    delete_employees_by_id_memory_by_memory_id.sync(lead.id, note.id, client=client)
    with pytest.raises(ArmadaApiError) as caught:
        get_employees_by_id_memory_by_memory_id.sync(lead.id, note.id, client=client)
    assert caught.value.status == 404


def test_employee_inbox_and_desk(client: ArmadaClient) -> None:
    employee = post_employees.sync(client=client, body=EmployeeCreateRequest(name="SDK desk", duties=[DutyEnum.BUILD]))
    employee_id = str(employee.id)
    page = post_employees_by_id_inbox_enumerate.sync(
        employee_id, client=client, body=EmployeeInboxEnumerateRequest(max_results=5)
    )
    assert page.objects == []
    desk = get_employees_by_id_desk.sync(employee_id, client=client)
    assert isinstance(desk, Desk)
    assert desk.employee_id == employee_id


def test_reports(client: ArmadaClient) -> None:
    page = post_reports_enumerate.sync(client=client, body=ReportEnumerateRequest(max_results=5))
    assert page.total_records >= 0


def test_notification_endpoints(client: ArmadaClient) -> None:
    put_outbound_allowed_networks.sync(
        client=client,
        body=OutboundAllowedNetworksRequest(
            networks=[OutboundAllowedNetworkEntry(network="10.31.0.0/16", reason="SDK")]
        ),
    )
    assert any(e.name == "proposal.waiting" for e in get_notification_endpoints_events.sync(client=client))
    written = post_notification_endpoints.sync(
        client=client,
        body=NotificationEndpointRequest(name="sdk-hook", url="http://10.31.0.9/hook", events=["freeze.placed"]),
    )
    assert isinstance(written, NotificationEndpointWriteResult)
    assert written.endpoint.id.startswith("nep_")
    secret = written.signing_secret
    assert isinstance(secret, str)
    assert secret.startswith("whsec_")
    read = get_notification_endpoints_by_id.sync(written.endpoint.id, client=client)
    assert secret not in str(read.to_dict())
    assert (
        post_notification_endpoints_enumerate.sync(client=client, body=EnumerationQuery(max_results=5)).total_records
        >= 1
    )
    delete_notification_endpoints_by_id.sync(written.endpoint.id, client=client)
    with pytest.raises(ArmadaApiError) as caught:
        get_notification_endpoints_by_id.sync(written.endpoint.id, client=client)
    assert caught.value.status == 404


def test_delivery_preferences(client: ArmadaClient) -> None:
    stored = put_inbox_preferences.sync(
        client=client,
        body=DeliveryPreferencesInput(
            tiers=[DeliveryTierPreferenceInput(tier=InboxTierEnum.NOTICE, mode=DeliveryModeEnum.PUSH_NOW)]
        ),
    )
    notice = [t for t in stored.tiers if t.tier == InboxTierEnum.NOTICE][0]
    assert notice.mode == DeliveryModeEnum.PUSH_NOW
    assert not notice.is_default
    read = get_inbox_preferences.sync(client=client)
    assert [t for t in read.tiers if t.tier == InboxTierEnum.DECISION][0].is_default


def test_insights(client: ArmadaClient) -> None:
    assert any(d.id == "attentionPerChange" for d in get_insights_definitions.sync(client=client))
    report = get_insights_attention.sync(client=client)
    headline = report.values["attentionPerChange"]
    # A server that has landed no change has no rate: withheld or unavailable, and never zero.
    assert headline.withheld or headline.unavailable
    assert not isinstance(headline.value, float)
    assert get_insights_status.sync(client=client).time_zone == "UTC"
    with pytest.raises(ArmadaApiError) as caught:
        get_insights_attention.sync(client=client, range_="soon")
    assert caught.value.status == 400

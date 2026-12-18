from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.objective_backlog_state_enum import ObjectiveBacklogStateEnum
from ..models.objective_effort_enum import ObjectiveEffortEnum
from ..models.objective_kind_enum import ObjectiveKindEnum
from ..models.objective_priority_enum import ObjectivePriorityEnum
from ..models.objective_status_enum import ObjectiveStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.selected_playbook import SelectedPlaybook


T = TypeVar("T", bound="Objective")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Status",
    "Kind",
    "Priority",
    "Rank",
    "BacklogState",
    "Effort",
    "BlockedByObjectiveIds",
    "SuggestedPlaybooks",
    "RefinementSessionIds",
    "Tags",
    "AcceptanceCriteria",
    "NonGoals",
    "RolloutConstraints",
    "EvidenceLinks",
    "FleetIds",
    "VesselIds",
    "PlanningSessionIds",
    "VoyageIds",
    "MissionIds",
    "CheckRunIds",
    "ReleaseIds",
    "DeploymentIds",
    "IncidentIds",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "LineageId",
    "Description",
    "Category",
    "Owner",
    "TargetVersion",
    "DueUtc",
    "ParentObjectiveId",
    "RefinementSummary",
    "SuggestedPipelineId",
    "SourceProvider",
    "SourceType",
    "SourceId",
    "SourceNumber",
    "SourceUrl",
    "SourceUpdatedUtc",
    "CompletedUtc",
)


@_attrs_define
class Objective:
    """
    Attributes:
        id (str):
        title (str):
        status (ObjectiveStatusEnum):
        kind (ObjectiveKindEnum):
        priority (ObjectivePriorityEnum):
        rank (int):
        backlog_state (ObjectiveBacklogStateEnum):
        effort (ObjectiveEffortEnum):
        blocked_by_objective_ids (list[str]):
        suggested_playbooks (list[SelectedPlaybook]):
        refinement_session_ids (list[str]):
        tags (list[str]):
        acceptance_criteria (list[str]):
        non_goals (list[str]):
        rollout_constraints (list[str]):
        evidence_links (list[str]):
        fleet_ids (list[str]):
        vessel_ids (list[str]):
        planning_session_ids (list[str]):
        voyage_ids (list[str]):
        mission_ids (list[str]):
        check_run_ids (list[str]):
        release_ids (list[str]):
        deployment_ids (list[str]):
        incident_ids (list[str]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        lineage_id (None | str | Unset):
        description (None | str | Unset):
        category (None | str | Unset):
        owner (None | str | Unset):
        target_version (None | str | Unset):
        due_utc (datetime.datetime | None | Unset):
        parent_objective_id (None | str | Unset):
        refinement_summary (None | str | Unset):
        suggested_pipeline_id (None | str | Unset):
        source_provider (None | str | Unset):
        source_type (None | str | Unset):
        source_id (None | str | Unset):
        source_number (int | None | Unset):
        source_url (None | str | Unset):
        source_updated_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    title: str
    status: ObjectiveStatusEnum
    kind: ObjectiveKindEnum
    priority: ObjectivePriorityEnum
    rank: int
    backlog_state: ObjectiveBacklogStateEnum
    effort: ObjectiveEffortEnum
    blocked_by_objective_ids: list[str]
    suggested_playbooks: list[SelectedPlaybook]
    refinement_session_ids: list[str]
    tags: list[str]
    acceptance_criteria: list[str]
    non_goals: list[str]
    rollout_constraints: list[str]
    evidence_links: list[str]
    fleet_ids: list[str]
    vessel_ids: list[str]
    planning_session_ids: list[str]
    voyage_ids: list[str]
    mission_ids: list[str]
    check_run_ids: list[str]
    release_ids: list[str]
    deployment_ids: list[str]
    incident_ids: list[str]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    category: None | str | Unset = UNSET
    owner: None | str | Unset = UNSET
    target_version: None | str | Unset = UNSET
    due_utc: datetime.datetime | None | Unset = UNSET
    parent_objective_id: None | str | Unset = UNSET
    refinement_summary: None | str | Unset = UNSET
    suggested_pipeline_id: None | str | Unset = UNSET
    source_provider: None | str | Unset = UNSET
    source_type: None | str | Unset = UNSET
    source_id: None | str | Unset = UNSET
    source_number: int | None | Unset = UNSET
    source_url: None | str | Unset = UNSET
    source_updated_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        title = self.title

        status = self.status.value

        kind = self.kind.value

        priority = self.priority.value

        rank = self.rank

        backlog_state = self.backlog_state.value

        effort = self.effort.value

        blocked_by_objective_ids = self.blocked_by_objective_ids

        suggested_playbooks = []
        for suggested_playbooks_item_data in self.suggested_playbooks:
            suggested_playbooks_item = suggested_playbooks_item_data.to_dict()
            suggested_playbooks.append(suggested_playbooks_item)

        refinement_session_ids = self.refinement_session_ids

        tags = self.tags

        acceptance_criteria = self.acceptance_criteria

        non_goals = self.non_goals

        rollout_constraints = self.rollout_constraints

        evidence_links = self.evidence_links

        fleet_ids = self.fleet_ids

        vessel_ids = self.vessel_ids

        planning_session_ids = self.planning_session_ids

        voyage_ids = self.voyage_ids

        mission_ids = self.mission_ids

        check_run_ids = self.check_run_ids

        release_ids = self.release_ids

        deployment_ids = self.deployment_ids

        incident_ids = self.incident_ids

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        category: None | str | Unset
        if isinstance(self.category, Unset):
            category = UNSET
        else:
            category = self.category

        owner: None | str | Unset
        if isinstance(self.owner, Unset):
            owner = UNSET
        else:
            owner = self.owner

        target_version: None | str | Unset
        if isinstance(self.target_version, Unset):
            target_version = UNSET
        else:
            target_version = self.target_version

        due_utc: None | str | Unset
        if isinstance(self.due_utc, Unset):
            due_utc = UNSET
        elif isinstance(self.due_utc, datetime.datetime):
            due_utc = utc_text(self.due_utc)
        else:
            due_utc = self.due_utc

        parent_objective_id: None | str | Unset
        if isinstance(self.parent_objective_id, Unset):
            parent_objective_id = UNSET
        else:
            parent_objective_id = self.parent_objective_id

        refinement_summary: None | str | Unset
        if isinstance(self.refinement_summary, Unset):
            refinement_summary = UNSET
        else:
            refinement_summary = self.refinement_summary

        suggested_pipeline_id: None | str | Unset
        if isinstance(self.suggested_pipeline_id, Unset):
            suggested_pipeline_id = UNSET
        else:
            suggested_pipeline_id = self.suggested_pipeline_id

        source_provider: None | str | Unset
        if isinstance(self.source_provider, Unset):
            source_provider = UNSET
        else:
            source_provider = self.source_provider

        source_type: None | str | Unset
        if isinstance(self.source_type, Unset):
            source_type = UNSET
        else:
            source_type = self.source_type

        source_id: None | str | Unset
        if isinstance(self.source_id, Unset):
            source_id = UNSET
        else:
            source_id = self.source_id

        source_number: int | None | Unset
        if isinstance(self.source_number, Unset):
            source_number = UNSET
        else:
            source_number = self.source_number

        source_url: None | str | Unset
        if isinstance(self.source_url, Unset):
            source_url = UNSET
        else:
            source_url = self.source_url

        source_updated_utc: None | str | Unset
        if isinstance(self.source_updated_utc, Unset):
            source_updated_utc = UNSET
        elif isinstance(self.source_updated_utc, datetime.datetime):
            source_updated_utc = utc_text(self.source_updated_utc)
        else:
            source_updated_utc = self.source_updated_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Title": title,
                "Status": status,
                "Kind": kind,
                "Priority": priority,
                "Rank": rank,
                "BacklogState": backlog_state,
                "Effort": effort,
                "BlockedByObjectiveIds": blocked_by_objective_ids,
                "SuggestedPlaybooks": suggested_playbooks,
                "RefinementSessionIds": refinement_session_ids,
                "Tags": tags,
                "AcceptanceCriteria": acceptance_criteria,
                "NonGoals": non_goals,
                "RolloutConstraints": rollout_constraints,
                "EvidenceLinks": evidence_links,
                "FleetIds": fleet_ids,
                "VesselIds": vessel_ids,
                "PlanningSessionIds": planning_session_ids,
                "VoyageIds": voyage_ids,
                "MissionIds": mission_ids,
                "CheckRunIds": check_run_ids,
                "ReleaseIds": release_ids,
                "DeploymentIds": deployment_ids,
                "IncidentIds": incident_ids,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if description is not UNSET:
            field_dict["Description"] = description
        if category is not UNSET:
            field_dict["Category"] = category
        if owner is not UNSET:
            field_dict["Owner"] = owner
        if target_version is not UNSET:
            field_dict["TargetVersion"] = target_version
        if due_utc is not UNSET:
            field_dict["DueUtc"] = due_utc
        if parent_objective_id is not UNSET:
            field_dict["ParentObjectiveId"] = parent_objective_id
        if refinement_summary is not UNSET:
            field_dict["RefinementSummary"] = refinement_summary
        if suggested_pipeline_id is not UNSET:
            field_dict["SuggestedPipelineId"] = suggested_pipeline_id
        if source_provider is not UNSET:
            field_dict["SourceProvider"] = source_provider
        if source_type is not UNSET:
            field_dict["SourceType"] = source_type
        if source_id is not UNSET:
            field_dict["SourceId"] = source_id
        if source_number is not UNSET:
            field_dict["SourceNumber"] = source_number
        if source_url is not UNSET:
            field_dict["SourceUrl"] = source_url
        if source_updated_utc is not UNSET:
            field_dict["SourceUpdatedUtc"] = source_updated_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.selected_playbook import SelectedPlaybook  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        status = ObjectiveStatusEnum(d.pop("Status"))

        kind = ObjectiveKindEnum(d.pop("Kind"))

        priority = ObjectivePriorityEnum(d.pop("Priority"))

        rank = d.pop("Rank")

        backlog_state = ObjectiveBacklogStateEnum(d.pop("BacklogState"))

        effort = ObjectiveEffortEnum(d.pop("Effort"))

        blocked_by_objective_ids = cast(list[str], d.pop("BlockedByObjectiveIds"))

        suggested_playbooks = []
        _suggested_playbooks = d.pop("SuggestedPlaybooks")
        for suggested_playbooks_item_data in _suggested_playbooks:
            suggested_playbooks_item = SelectedPlaybook.from_dict(suggested_playbooks_item_data)

            suggested_playbooks.append(suggested_playbooks_item)

        refinement_session_ids = cast(list[str], d.pop("RefinementSessionIds"))

        tags = cast(list[str], d.pop("Tags"))

        acceptance_criteria = cast(list[str], d.pop("AcceptanceCriteria"))

        non_goals = cast(list[str], d.pop("NonGoals"))

        rollout_constraints = cast(list[str], d.pop("RolloutConstraints"))

        evidence_links = cast(list[str], d.pop("EvidenceLinks"))

        fleet_ids = cast(list[str], d.pop("FleetIds"))

        vessel_ids = cast(list[str], d.pop("VesselIds"))

        planning_session_ids = cast(list[str], d.pop("PlanningSessionIds"))

        voyage_ids = cast(list[str], d.pop("VoyageIds"))

        mission_ids = cast(list[str], d.pop("MissionIds"))

        check_run_ids = cast(list[str], d.pop("CheckRunIds"))

        release_ids = cast(list[str], d.pop("ReleaseIds"))

        deployment_ids = cast(list[str], d.pop("DeploymentIds"))

        incident_ids = cast(list[str], d.pop("IncidentIds"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_category(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        category = _parse_category(d.pop("Category", UNSET))

        def _parse_owner(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        owner = _parse_owner(d.pop("Owner", UNSET))

        def _parse_target_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_version = _parse_target_version(d.pop("TargetVersion", UNSET))

        def _parse_due_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                due_utc_type_0 = datetime.datetime.fromisoformat(data)

                return due_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        due_utc = _parse_due_utc(d.pop("DueUtc", UNSET))

        def _parse_parent_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_objective_id = _parse_parent_objective_id(d.pop("ParentObjectiveId", UNSET))

        def _parse_refinement_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        refinement_summary = _parse_refinement_summary(d.pop("RefinementSummary", UNSET))

        def _parse_suggested_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suggested_pipeline_id = _parse_suggested_pipeline_id(d.pop("SuggestedPipelineId", UNSET))

        def _parse_source_provider(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_provider = _parse_source_provider(d.pop("SourceProvider", UNSET))

        def _parse_source_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_type = _parse_source_type(d.pop("SourceType", UNSET))

        def _parse_source_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_id = _parse_source_id(d.pop("SourceId", UNSET))

        def _parse_source_number(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        source_number = _parse_source_number(d.pop("SourceNumber", UNSET))

        def _parse_source_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_url = _parse_source_url(d.pop("SourceUrl", UNSET))

        def _parse_source_updated_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                source_updated_utc_type_0 = datetime.datetime.fromisoformat(data)

                return source_updated_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        source_updated_utc = _parse_source_updated_utc(d.pop("SourceUpdatedUtc", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        objective = cls(
            id=id,
            title=title,
            status=status,
            kind=kind,
            priority=priority,
            rank=rank,
            backlog_state=backlog_state,
            effort=effort,
            blocked_by_objective_ids=blocked_by_objective_ids,
            suggested_playbooks=suggested_playbooks,
            refinement_session_ids=refinement_session_ids,
            tags=tags,
            acceptance_criteria=acceptance_criteria,
            non_goals=non_goals,
            rollout_constraints=rollout_constraints,
            evidence_links=evidence_links,
            fleet_ids=fleet_ids,
            vessel_ids=vessel_ids,
            planning_session_ids=planning_session_ids,
            voyage_ids=voyage_ids,
            mission_ids=mission_ids,
            check_run_ids=check_run_ids,
            release_ids=release_ids,
            deployment_ids=deployment_ids,
            incident_ids=incident_ids,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            lineage_id=lineage_id,
            description=description,
            category=category,
            owner=owner,
            target_version=target_version,
            due_utc=due_utc,
            parent_objective_id=parent_objective_id,
            refinement_summary=refinement_summary,
            suggested_pipeline_id=suggested_pipeline_id,
            source_provider=source_provider,
            source_type=source_type,
            source_id=source_id,
            source_number=source_number,
            source_url=source_url,
            source_updated_utc=source_updated_utc,
            completed_utc=completed_utc,
        )

        objective.additional_properties = d
        return objective

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties

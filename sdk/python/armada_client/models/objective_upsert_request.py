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
    from ..models.selected_playbook_input import SelectedPlaybookInput


T = TypeVar("T", bound="ObjectiveUpsertRequest")

_WIRE_NAMES = camel_names(
    "Title",
    "Description",
    "Status",
    "Kind",
    "Category",
    "Priority",
    "Rank",
    "BacklogState",
    "Effort",
    "Owner",
    "TargetVersion",
    "DueUtc",
    "ParentObjectiveId",
    "BlockedByObjectiveIds",
    "RefinementSummary",
    "SuggestedPipelineId",
    "SuggestedPlaybooks",
    "Tags",
    "AcceptanceCriteria",
    "NonGoals",
    "RolloutConstraints",
    "EvidenceLinks",
    "FleetIds",
    "VesselIds",
    "PlanningSessionIds",
    "RefinementSessionIds",
    "VoyageIds",
    "MissionIds",
    "CheckRunIds",
    "ReleaseIds",
    "DeploymentIds",
    "IncidentIds",
)


@_attrs_define
class ObjectiveUpsertRequest:
    """
    Attributes:
        title (None | str | Unset):
        description (None | str | Unset):
        status (None | ObjectiveStatusEnum | Unset):
        kind (None | ObjectiveKindEnum | Unset):
        category (None | str | Unset):
        priority (None | ObjectivePriorityEnum | Unset):
        rank (int | None | Unset):
        backlog_state (None | ObjectiveBacklogStateEnum | Unset):
        effort (None | ObjectiveEffortEnum | Unset):
        owner (None | str | Unset):
        target_version (None | str | Unset):
        due_utc (datetime.datetime | None | Unset):
        parent_objective_id (None | str | Unset):
        blocked_by_objective_ids (list[str] | None | Unset):
        refinement_summary (None | str | Unset):
        suggested_pipeline_id (None | str | Unset):
        suggested_playbooks (list[SelectedPlaybookInput] | None | Unset):
        tags (list[str] | None | Unset):
        acceptance_criteria (list[str] | None | Unset):
        non_goals (list[str] | None | Unset):
        rollout_constraints (list[str] | None | Unset):
        evidence_links (list[str] | None | Unset):
        fleet_ids (list[str] | None | Unset):
        vessel_ids (list[str] | None | Unset):
        planning_session_ids (list[str] | None | Unset):
        refinement_session_ids (list[str] | None | Unset):
        voyage_ids (list[str] | None | Unset):
        mission_ids (list[str] | None | Unset):
        check_run_ids (list[str] | None | Unset):
        release_ids (list[str] | None | Unset):
        deployment_ids (list[str] | None | Unset):
        incident_ids (list[str] | None | Unset):
    """

    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    status: None | ObjectiveStatusEnum | Unset = UNSET
    kind: None | ObjectiveKindEnum | Unset = UNSET
    category: None | str | Unset = UNSET
    priority: None | ObjectivePriorityEnum | Unset = UNSET
    rank: int | None | Unset = UNSET
    backlog_state: None | ObjectiveBacklogStateEnum | Unset = UNSET
    effort: None | ObjectiveEffortEnum | Unset = UNSET
    owner: None | str | Unset = UNSET
    target_version: None | str | Unset = UNSET
    due_utc: datetime.datetime | None | Unset = UNSET
    parent_objective_id: None | str | Unset = UNSET
    blocked_by_objective_ids: list[str] | None | Unset = UNSET
    refinement_summary: None | str | Unset = UNSET
    suggested_pipeline_id: None | str | Unset = UNSET
    suggested_playbooks: list[SelectedPlaybookInput] | None | Unset = UNSET
    tags: list[str] | None | Unset = UNSET
    acceptance_criteria: list[str] | None | Unset = UNSET
    non_goals: list[str] | None | Unset = UNSET
    rollout_constraints: list[str] | None | Unset = UNSET
    evidence_links: list[str] | None | Unset = UNSET
    fleet_ids: list[str] | None | Unset = UNSET
    vessel_ids: list[str] | None | Unset = UNSET
    planning_session_ids: list[str] | None | Unset = UNSET
    refinement_session_ids: list[str] | None | Unset = UNSET
    voyage_ids: list[str] | None | Unset = UNSET
    mission_ids: list[str] | None | Unset = UNSET
    check_run_ids: list[str] | None | Unset = UNSET
    release_ids: list[str] | None | Unset = UNSET
    deployment_ids: list[str] | None | Unset = UNSET
    incident_ids: list[str] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, ObjectiveStatusEnum):
            status = self.status.value
        else:
            status = self.status

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, ObjectiveKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        category: None | str | Unset
        if isinstance(self.category, Unset):
            category = UNSET
        else:
            category = self.category

        priority: None | str | Unset
        if isinstance(self.priority, Unset):
            priority = UNSET
        elif isinstance(self.priority, ObjectivePriorityEnum):
            priority = self.priority.value
        else:
            priority = self.priority

        rank: int | None | Unset
        if isinstance(self.rank, Unset):
            rank = UNSET
        else:
            rank = self.rank

        backlog_state: None | str | Unset
        if isinstance(self.backlog_state, Unset):
            backlog_state = UNSET
        elif isinstance(self.backlog_state, ObjectiveBacklogStateEnum):
            backlog_state = self.backlog_state.value
        else:
            backlog_state = self.backlog_state

        effort: None | str | Unset
        if isinstance(self.effort, Unset):
            effort = UNSET
        elif isinstance(self.effort, ObjectiveEffortEnum):
            effort = self.effort.value
        else:
            effort = self.effort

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

        blocked_by_objective_ids: list[str] | None | Unset
        if isinstance(self.blocked_by_objective_ids, Unset):
            blocked_by_objective_ids = UNSET
        elif isinstance(self.blocked_by_objective_ids, list):
            blocked_by_objective_ids = self.blocked_by_objective_ids

        else:
            blocked_by_objective_ids = self.blocked_by_objective_ids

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

        suggested_playbooks: list[dict[str, Any]] | None | Unset
        if isinstance(self.suggested_playbooks, Unset):
            suggested_playbooks = UNSET
        elif isinstance(self.suggested_playbooks, list):
            suggested_playbooks = []
            for suggested_playbooks_type_0_item_data in self.suggested_playbooks:
                suggested_playbooks_type_0_item = suggested_playbooks_type_0_item_data.to_dict()
                suggested_playbooks.append(suggested_playbooks_type_0_item)

        else:
            suggested_playbooks = self.suggested_playbooks

        tags: list[str] | None | Unset
        if isinstance(self.tags, Unset):
            tags = UNSET
        elif isinstance(self.tags, list):
            tags = self.tags

        else:
            tags = self.tags

        acceptance_criteria: list[str] | None | Unset
        if isinstance(self.acceptance_criteria, Unset):
            acceptance_criteria = UNSET
        elif isinstance(self.acceptance_criteria, list):
            acceptance_criteria = self.acceptance_criteria

        else:
            acceptance_criteria = self.acceptance_criteria

        non_goals: list[str] | None | Unset
        if isinstance(self.non_goals, Unset):
            non_goals = UNSET
        elif isinstance(self.non_goals, list):
            non_goals = self.non_goals

        else:
            non_goals = self.non_goals

        rollout_constraints: list[str] | None | Unset
        if isinstance(self.rollout_constraints, Unset):
            rollout_constraints = UNSET
        elif isinstance(self.rollout_constraints, list):
            rollout_constraints = self.rollout_constraints

        else:
            rollout_constraints = self.rollout_constraints

        evidence_links: list[str] | None | Unset
        if isinstance(self.evidence_links, Unset):
            evidence_links = UNSET
        elif isinstance(self.evidence_links, list):
            evidence_links = self.evidence_links

        else:
            evidence_links = self.evidence_links

        fleet_ids: list[str] | None | Unset
        if isinstance(self.fleet_ids, Unset):
            fleet_ids = UNSET
        elif isinstance(self.fleet_ids, list):
            fleet_ids = self.fleet_ids

        else:
            fleet_ids = self.fleet_ids

        vessel_ids: list[str] | None | Unset
        if isinstance(self.vessel_ids, Unset):
            vessel_ids = UNSET
        elif isinstance(self.vessel_ids, list):
            vessel_ids = self.vessel_ids

        else:
            vessel_ids = self.vessel_ids

        planning_session_ids: list[str] | None | Unset
        if isinstance(self.planning_session_ids, Unset):
            planning_session_ids = UNSET
        elif isinstance(self.planning_session_ids, list):
            planning_session_ids = self.planning_session_ids

        else:
            planning_session_ids = self.planning_session_ids

        refinement_session_ids: list[str] | None | Unset
        if isinstance(self.refinement_session_ids, Unset):
            refinement_session_ids = UNSET
        elif isinstance(self.refinement_session_ids, list):
            refinement_session_ids = self.refinement_session_ids

        else:
            refinement_session_ids = self.refinement_session_ids

        voyage_ids: list[str] | None | Unset
        if isinstance(self.voyage_ids, Unset):
            voyage_ids = UNSET
        elif isinstance(self.voyage_ids, list):
            voyage_ids = self.voyage_ids

        else:
            voyage_ids = self.voyage_ids

        mission_ids: list[str] | None | Unset
        if isinstance(self.mission_ids, Unset):
            mission_ids = UNSET
        elif isinstance(self.mission_ids, list):
            mission_ids = self.mission_ids

        else:
            mission_ids = self.mission_ids

        check_run_ids: list[str] | None | Unset
        if isinstance(self.check_run_ids, Unset):
            check_run_ids = UNSET
        elif isinstance(self.check_run_ids, list):
            check_run_ids = self.check_run_ids

        else:
            check_run_ids = self.check_run_ids

        release_ids: list[str] | None | Unset
        if isinstance(self.release_ids, Unset):
            release_ids = UNSET
        elif isinstance(self.release_ids, list):
            release_ids = self.release_ids

        else:
            release_ids = self.release_ids

        deployment_ids: list[str] | None | Unset
        if isinstance(self.deployment_ids, Unset):
            deployment_ids = UNSET
        elif isinstance(self.deployment_ids, list):
            deployment_ids = self.deployment_ids

        else:
            deployment_ids = self.deployment_ids

        incident_ids: list[str] | None | Unset
        if isinstance(self.incident_ids, Unset):
            incident_ids = UNSET
        elif isinstance(self.incident_ids, list):
            incident_ids = self.incident_ids

        else:
            incident_ids = self.incident_ids

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if status is not UNSET:
            field_dict["Status"] = status
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if category is not UNSET:
            field_dict["Category"] = category
        if priority is not UNSET:
            field_dict["Priority"] = priority
        if rank is not UNSET:
            field_dict["Rank"] = rank
        if backlog_state is not UNSET:
            field_dict["BacklogState"] = backlog_state
        if effort is not UNSET:
            field_dict["Effort"] = effort
        if owner is not UNSET:
            field_dict["Owner"] = owner
        if target_version is not UNSET:
            field_dict["TargetVersion"] = target_version
        if due_utc is not UNSET:
            field_dict["DueUtc"] = due_utc
        if parent_objective_id is not UNSET:
            field_dict["ParentObjectiveId"] = parent_objective_id
        if blocked_by_objective_ids is not UNSET:
            field_dict["BlockedByObjectiveIds"] = blocked_by_objective_ids
        if refinement_summary is not UNSET:
            field_dict["RefinementSummary"] = refinement_summary
        if suggested_pipeline_id is not UNSET:
            field_dict["SuggestedPipelineId"] = suggested_pipeline_id
        if suggested_playbooks is not UNSET:
            field_dict["SuggestedPlaybooks"] = suggested_playbooks
        if tags is not UNSET:
            field_dict["Tags"] = tags
        if acceptance_criteria is not UNSET:
            field_dict["AcceptanceCriteria"] = acceptance_criteria
        if non_goals is not UNSET:
            field_dict["NonGoals"] = non_goals
        if rollout_constraints is not UNSET:
            field_dict["RolloutConstraints"] = rollout_constraints
        if evidence_links is not UNSET:
            field_dict["EvidenceLinks"] = evidence_links
        if fleet_ids is not UNSET:
            field_dict["FleetIds"] = fleet_ids
        if vessel_ids is not UNSET:
            field_dict["VesselIds"] = vessel_ids
        if planning_session_ids is not UNSET:
            field_dict["PlanningSessionIds"] = planning_session_ids
        if refinement_session_ids is not UNSET:
            field_dict["RefinementSessionIds"] = refinement_session_ids
        if voyage_ids is not UNSET:
            field_dict["VoyageIds"] = voyage_ids
        if mission_ids is not UNSET:
            field_dict["MissionIds"] = mission_ids
        if check_run_ids is not UNSET:
            field_dict["CheckRunIds"] = check_run_ids
        if release_ids is not UNSET:
            field_dict["ReleaseIds"] = release_ids
        if deployment_ids is not UNSET:
            field_dict["DeploymentIds"] = deployment_ids
        if incident_ids is not UNSET:
            field_dict["IncidentIds"] = incident_ids

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.selected_playbook_input import SelectedPlaybookInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_status(data: object) -> None | ObjectiveStatusEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                status_type_0 = ObjectiveStatusEnum(data)

                return status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectiveStatusEnum | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_kind(data: object) -> None | ObjectiveKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = ObjectiveKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectiveKindEnum | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_category(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        category = _parse_category(d.pop("Category", UNSET))

        def _parse_priority(data: object) -> None | ObjectivePriorityEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                priority_type_0 = ObjectivePriorityEnum(data)

                return priority_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectivePriorityEnum | Unset, data)

        priority = _parse_priority(d.pop("Priority", UNSET))

        def _parse_rank(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        rank = _parse_rank(d.pop("Rank", UNSET))

        def _parse_backlog_state(data: object) -> None | ObjectiveBacklogStateEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                backlog_state_type_0 = ObjectiveBacklogStateEnum(data)

                return backlog_state_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectiveBacklogStateEnum | Unset, data)

        backlog_state = _parse_backlog_state(d.pop("BacklogState", UNSET))

        def _parse_effort(data: object) -> None | ObjectiveEffortEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                effort_type_0 = ObjectiveEffortEnum(data)

                return effort_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectiveEffortEnum | Unset, data)

        effort = _parse_effort(d.pop("Effort", UNSET))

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

        def _parse_blocked_by_objective_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                blocked_by_objective_ids_type_0 = cast(list[str], data)

                return blocked_by_objective_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        blocked_by_objective_ids = _parse_blocked_by_objective_ids(d.pop("BlockedByObjectiveIds", UNSET))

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

        def _parse_suggested_playbooks(data: object) -> list[SelectedPlaybookInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                suggested_playbooks_type_0 = []
                _suggested_playbooks_type_0 = data
                for suggested_playbooks_type_0_item_data in _suggested_playbooks_type_0:
                    suggested_playbooks_type_0_item = SelectedPlaybookInput.from_dict(
                        suggested_playbooks_type_0_item_data
                    )

                    suggested_playbooks_type_0.append(suggested_playbooks_type_0_item)

                return suggested_playbooks_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[SelectedPlaybookInput] | None | Unset, data)

        suggested_playbooks = _parse_suggested_playbooks(d.pop("SuggestedPlaybooks", UNSET))

        def _parse_tags(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                tags_type_0 = cast(list[str], data)

                return tags_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        tags = _parse_tags(d.pop("Tags", UNSET))

        def _parse_acceptance_criteria(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                acceptance_criteria_type_0 = cast(list[str], data)

                return acceptance_criteria_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        acceptance_criteria = _parse_acceptance_criteria(d.pop("AcceptanceCriteria", UNSET))

        def _parse_non_goals(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                non_goals_type_0 = cast(list[str], data)

                return non_goals_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        non_goals = _parse_non_goals(d.pop("NonGoals", UNSET))

        def _parse_rollout_constraints(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                rollout_constraints_type_0 = cast(list[str], data)

                return rollout_constraints_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        rollout_constraints = _parse_rollout_constraints(d.pop("RolloutConstraints", UNSET))

        def _parse_evidence_links(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                evidence_links_type_0 = cast(list[str], data)

                return evidence_links_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        evidence_links = _parse_evidence_links(d.pop("EvidenceLinks", UNSET))

        def _parse_fleet_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                fleet_ids_type_0 = cast(list[str], data)

                return fleet_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        fleet_ids = _parse_fleet_ids(d.pop("FleetIds", UNSET))

        def _parse_vessel_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                vessel_ids_type_0 = cast(list[str], data)

                return vessel_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        vessel_ids = _parse_vessel_ids(d.pop("VesselIds", UNSET))

        def _parse_planning_session_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                planning_session_ids_type_0 = cast(list[str], data)

                return planning_session_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        planning_session_ids = _parse_planning_session_ids(d.pop("PlanningSessionIds", UNSET))

        def _parse_refinement_session_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                refinement_session_ids_type_0 = cast(list[str], data)

                return refinement_session_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        refinement_session_ids = _parse_refinement_session_ids(d.pop("RefinementSessionIds", UNSET))

        def _parse_voyage_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                voyage_ids_type_0 = cast(list[str], data)

                return voyage_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        voyage_ids = _parse_voyage_ids(d.pop("VoyageIds", UNSET))

        def _parse_mission_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                mission_ids_type_0 = cast(list[str], data)

                return mission_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        mission_ids = _parse_mission_ids(d.pop("MissionIds", UNSET))

        def _parse_check_run_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                check_run_ids_type_0 = cast(list[str], data)

                return check_run_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        check_run_ids = _parse_check_run_ids(d.pop("CheckRunIds", UNSET))

        def _parse_release_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                release_ids_type_0 = cast(list[str], data)

                return release_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        release_ids = _parse_release_ids(d.pop("ReleaseIds", UNSET))

        def _parse_deployment_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                deployment_ids_type_0 = cast(list[str], data)

                return deployment_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        deployment_ids = _parse_deployment_ids(d.pop("DeploymentIds", UNSET))

        def _parse_incident_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                incident_ids_type_0 = cast(list[str], data)

                return incident_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        incident_ids = _parse_incident_ids(d.pop("IncidentIds", UNSET))

        objective_upsert_request = cls(
            title=title,
            description=description,
            status=status,
            kind=kind,
            category=category,
            priority=priority,
            rank=rank,
            backlog_state=backlog_state,
            effort=effort,
            owner=owner,
            target_version=target_version,
            due_utc=due_utc,
            parent_objective_id=parent_objective_id,
            blocked_by_objective_ids=blocked_by_objective_ids,
            refinement_summary=refinement_summary,
            suggested_pipeline_id=suggested_pipeline_id,
            suggested_playbooks=suggested_playbooks,
            tags=tags,
            acceptance_criteria=acceptance_criteria,
            non_goals=non_goals,
            rollout_constraints=rollout_constraints,
            evidence_links=evidence_links,
            fleet_ids=fleet_ids,
            vessel_ids=vessel_ids,
            planning_session_ids=planning_session_ids,
            refinement_session_ids=refinement_session_ids,
            voyage_ids=voyage_ids,
            mission_ids=mission_ids,
            check_run_ids=check_run_ids,
            release_ids=release_ids,
            deployment_ids=deployment_ids,
            incident_ids=incident_ids,
        )

        objective_upsert_request.additional_properties = d
        return objective_upsert_request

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

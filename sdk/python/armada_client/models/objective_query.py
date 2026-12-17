from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.objective_backlog_state_enum import ObjectiveBacklogStateEnum
from ..models.objective_effort_enum import ObjectiveEffortEnum
from ..models.objective_kind_enum import ObjectiveKindEnum
from ..models.objective_priority_enum import ObjectivePriorityEnum
from ..models.objective_status_enum import ObjectiveStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ObjectiveQuery")

_WIRE_NAMES = camel_names(
    "TenantId",
    "UserId",
    "Owner",
    "Category",
    "ParentObjectiveId",
    "VesselId",
    "FleetId",
    "PlanningSessionId",
    "VoyageId",
    "MissionId",
    "CheckRunId",
    "ReleaseId",
    "DeploymentId",
    "IncidentId",
    "Tag",
    "Status",
    "BacklogState",
    "Kind",
    "Priority",
    "Effort",
    "TargetVersion",
    "Search",
    "FromUtc",
    "ToUtc",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class ObjectiveQuery:
    """
    Attributes:
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        owner (None | str | Unset):
        category (None | str | Unset):
        parent_objective_id (None | str | Unset):
        vessel_id (None | str | Unset):
        fleet_id (None | str | Unset):
        planning_session_id (None | str | Unset):
        voyage_id (None | str | Unset):
        mission_id (None | str | Unset):
        check_run_id (None | str | Unset):
        release_id (None | str | Unset):
        deployment_id (None | str | Unset):
        incident_id (None | str | Unset):
        tag (None | str | Unset):
        status (None | ObjectiveStatusEnum | Unset):
        backlog_state (None | ObjectiveBacklogStateEnum | Unset):
        kind (None | ObjectiveKindEnum | Unset):
        priority (None | ObjectivePriorityEnum | Unset):
        effort (None | ObjectiveEffortEnum | Unset):
        target_version (None | str | Unset):
        search (None | str | Unset):
        from_utc (datetime.datetime | None | Unset):
        to_utc (datetime.datetime | None | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    owner: None | str | Unset = UNSET
    category: None | str | Unset = UNSET
    parent_objective_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    planning_session_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    check_run_id: None | str | Unset = UNSET
    release_id: None | str | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    incident_id: None | str | Unset = UNSET
    tag: None | str | Unset = UNSET
    status: None | ObjectiveStatusEnum | Unset = UNSET
    backlog_state: None | ObjectiveBacklogStateEnum | Unset = UNSET
    kind: None | ObjectiveKindEnum | Unset = UNSET
    priority: None | ObjectivePriorityEnum | Unset = UNSET
    effort: None | ObjectiveEffortEnum | Unset = UNSET
    target_version: None | str | Unset = UNSET
    search: None | str | Unset = UNSET
    from_utc: datetime.datetime | None | Unset = UNSET
    to_utc: datetime.datetime | None | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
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

        owner: None | str | Unset
        if isinstance(self.owner, Unset):
            owner = UNSET
        else:
            owner = self.owner

        category: None | str | Unset
        if isinstance(self.category, Unset):
            category = UNSET
        else:
            category = self.category

        parent_objective_id: None | str | Unset
        if isinstance(self.parent_objective_id, Unset):
            parent_objective_id = UNSET
        else:
            parent_objective_id = self.parent_objective_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        planning_session_id: None | str | Unset
        if isinstance(self.planning_session_id, Unset):
            planning_session_id = UNSET
        else:
            planning_session_id = self.planning_session_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        check_run_id: None | str | Unset
        if isinstance(self.check_run_id, Unset):
            check_run_id = UNSET
        else:
            check_run_id = self.check_run_id

        release_id: None | str | Unset
        if isinstance(self.release_id, Unset):
            release_id = UNSET
        else:
            release_id = self.release_id

        deployment_id: None | str | Unset
        if isinstance(self.deployment_id, Unset):
            deployment_id = UNSET
        else:
            deployment_id = self.deployment_id

        incident_id: None | str | Unset
        if isinstance(self.incident_id, Unset):
            incident_id = UNSET
        else:
            incident_id = self.incident_id

        tag: None | str | Unset
        if isinstance(self.tag, Unset):
            tag = UNSET
        else:
            tag = self.tag

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, ObjectiveStatusEnum):
            status = self.status.value
        else:
            status = self.status

        backlog_state: None | str | Unset
        if isinstance(self.backlog_state, Unset):
            backlog_state = UNSET
        elif isinstance(self.backlog_state, ObjectiveBacklogStateEnum):
            backlog_state = self.backlog_state.value
        else:
            backlog_state = self.backlog_state

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, ObjectiveKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        priority: None | str | Unset
        if isinstance(self.priority, Unset):
            priority = UNSET
        elif isinstance(self.priority, ObjectivePriorityEnum):
            priority = self.priority.value
        else:
            priority = self.priority

        effort: None | str | Unset
        if isinstance(self.effort, Unset):
            effort = UNSET
        elif isinstance(self.effort, ObjectiveEffortEnum):
            effort = self.effort.value
        else:
            effort = self.effort

        target_version: None | str | Unset
        if isinstance(self.target_version, Unset):
            target_version = UNSET
        else:
            target_version = self.target_version

        search: None | str | Unset
        if isinstance(self.search, Unset):
            search = UNSET
        else:
            search = self.search

        from_utc: None | str | Unset
        if isinstance(self.from_utc, Unset):
            from_utc = UNSET
        elif isinstance(self.from_utc, datetime.datetime):
            from_utc = utc_text(self.from_utc)
        else:
            from_utc = self.from_utc

        to_utc: None | str | Unset
        if isinstance(self.to_utc, Unset):
            to_utc = UNSET
        elif isinstance(self.to_utc, datetime.datetime):
            to_utc = utc_text(self.to_utc)
        else:
            to_utc = self.to_utc

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if owner is not UNSET:
            field_dict["Owner"] = owner
        if category is not UNSET:
            field_dict["Category"] = category
        if parent_objective_id is not UNSET:
            field_dict["ParentObjectiveId"] = parent_objective_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if planning_session_id is not UNSET:
            field_dict["PlanningSessionId"] = planning_session_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if check_run_id is not UNSET:
            field_dict["CheckRunId"] = check_run_id
        if release_id is not UNSET:
            field_dict["ReleaseId"] = release_id
        if deployment_id is not UNSET:
            field_dict["DeploymentId"] = deployment_id
        if incident_id is not UNSET:
            field_dict["IncidentId"] = incident_id
        if tag is not UNSET:
            field_dict["Tag"] = tag
        if status is not UNSET:
            field_dict["Status"] = status
        if backlog_state is not UNSET:
            field_dict["BacklogState"] = backlog_state
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if priority is not UNSET:
            field_dict["Priority"] = priority
        if effort is not UNSET:
            field_dict["Effort"] = effort
        if target_version is not UNSET:
            field_dict["TargetVersion"] = target_version
        if search is not UNSET:
            field_dict["Search"] = search
        if from_utc is not UNSET:
            field_dict["FromUtc"] = from_utc
        if to_utc is not UNSET:
            field_dict["ToUtc"] = to_utc
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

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

        def _parse_owner(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        owner = _parse_owner(d.pop("Owner", UNSET))

        def _parse_category(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        category = _parse_category(d.pop("Category", UNSET))

        def _parse_parent_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_objective_id = _parse_parent_objective_id(d.pop("ParentObjectiveId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_planning_session_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        planning_session_id = _parse_planning_session_id(d.pop("PlanningSessionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_check_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        check_run_id = _parse_check_run_id(d.pop("CheckRunId", UNSET))

        def _parse_release_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_id = _parse_release_id(d.pop("ReleaseId", UNSET))

        def _parse_deployment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_id = _parse_deployment_id(d.pop("DeploymentId", UNSET))

        def _parse_incident_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        incident_id = _parse_incident_id(d.pop("IncidentId", UNSET))

        def _parse_tag(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tag = _parse_tag(d.pop("Tag", UNSET))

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

        def _parse_target_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_version = _parse_target_version(d.pop("TargetVersion", UNSET))

        def _parse_search(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        search = _parse_search(d.pop("Search", UNSET))

        def _parse_from_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                from_utc_type_0 = datetime.datetime.fromisoformat(data)

                return from_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        from_utc = _parse_from_utc(d.pop("FromUtc", UNSET))

        def _parse_to_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                to_utc_type_0 = datetime.datetime.fromisoformat(data)

                return to_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        to_utc = _parse_to_utc(d.pop("ToUtc", UNSET))

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        objective_query = cls(
            tenant_id=tenant_id,
            user_id=user_id,
            owner=owner,
            category=category,
            parent_objective_id=parent_objective_id,
            vessel_id=vessel_id,
            fleet_id=fleet_id,
            planning_session_id=planning_session_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            check_run_id=check_run_id,
            release_id=release_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            tag=tag,
            status=status,
            backlog_state=backlog_state,
            kind=kind,
            priority=priority,
            effort=effort,
            target_version=target_version,
            search=search,
            from_utc=from_utc,
            to_utc=to_utc,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        objective_query.additional_properties = d
        return objective_query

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

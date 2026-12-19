from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.enumeration_order_enum import EnumerationOrderEnum
from ..models.mission_wait_gate_enum import MissionWaitGateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="HistoricalTimelineQuery")

_WIRE_NAMES = camel_names(
    "ObjectiveId",
    "EnvironmentId",
    "DeploymentId",
    "IncidentId",
    "PostmortemOnly",
    "ExcludeReadRequests",
    "Actor",
    "Text",
    "SourceTypes",
    "FromUtc",
    "ToUtc",
    "Order",
    "CreatedAfter",
    "CreatedBefore",
    "UpdatedAfter",
    "UpdatedBefore",
    "Status",
    "FleetId",
    "VesselId",
    "CaptainId",
    "Employee",
    "VoyageId",
    "MissionId",
    "EventType",
    "SignalType",
    "ToCaptainId",
    "UnreadOnly",
    "ParentMissionId",
    "RootsOnly",
    "WaitingGate",
    "MaxConcurrency",
    "LoginId",
    "LineageId",
    "ConversationId",
    "UserId",
    "TenantId",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class HistoricalTimelineQuery:
    """
    Attributes:
        objective_id (None | str | Unset):
        environment_id (None | str | Unset):
        deployment_id (None | str | Unset):
        incident_id (None | str | Unset):
        postmortem_only (bool | Unset):
        exclude_read_requests (bool | Unset):
        actor (None | str | Unset):
        text (None | str | Unset):
        source_types (list[str] | Unset):
        from_utc (datetime.datetime | None | Unset):
        to_utc (datetime.datetime | None | Unset):
        order (EnumerationOrderEnum | Unset):
        created_after (datetime.datetime | None | Unset):
        created_before (datetime.datetime | None | Unset):
        updated_after (datetime.datetime | None | Unset):
        updated_before (datetime.datetime | None | Unset):
        status (None | str | Unset):
        fleet_id (None | str | Unset):
        vessel_id (None | str | Unset):
        captain_id (None | str | Unset):
        employee (None | str | Unset):
        voyage_id (None | str | Unset):
        mission_id (None | str | Unset):
        event_type (None | str | Unset):
        signal_type (None | str | Unset):
        to_captain_id (None | str | Unset):
        unread_only (bool | None | Unset):
        parent_mission_id (None | str | Unset):
        roots_only (bool | None | Unset):
        waiting_gate (MissionWaitGateEnum | None | Unset):
        max_concurrency (int | None | Unset):
        login_id (None | str | Unset):
        lineage_id (None | str | Unset):
        conversation_id (None | str | Unset):
        user_id (None | str | Unset):
        tenant_id (None | str | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    objective_id: None | str | Unset = UNSET
    environment_id: None | str | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    incident_id: None | str | Unset = UNSET
    postmortem_only: bool | Unset = UNSET
    exclude_read_requests: bool | Unset = UNSET
    actor: None | str | Unset = UNSET
    text: None | str | Unset = UNSET
    source_types: list[str] | Unset = UNSET
    from_utc: datetime.datetime | None | Unset = UNSET
    to_utc: datetime.datetime | None | Unset = UNSET
    order: EnumerationOrderEnum | Unset = UNSET
    created_after: datetime.datetime | None | Unset = UNSET
    created_before: datetime.datetime | None | Unset = UNSET
    updated_after: datetime.datetime | None | Unset = UNSET
    updated_before: datetime.datetime | None | Unset = UNSET
    status: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    employee: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    event_type: None | str | Unset = UNSET
    signal_type: None | str | Unset = UNSET
    to_captain_id: None | str | Unset = UNSET
    unread_only: bool | None | Unset = UNSET
    parent_mission_id: None | str | Unset = UNSET
    roots_only: bool | None | Unset = UNSET
    waiting_gate: MissionWaitGateEnum | None | Unset = UNSET
    max_concurrency: int | None | Unset = UNSET
    login_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    conversation_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        environment_id: None | str | Unset
        if isinstance(self.environment_id, Unset):
            environment_id = UNSET
        else:
            environment_id = self.environment_id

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

        postmortem_only = self.postmortem_only

        exclude_read_requests = self.exclude_read_requests

        actor: None | str | Unset
        if isinstance(self.actor, Unset):
            actor = UNSET
        else:
            actor = self.actor

        text: None | str | Unset
        if isinstance(self.text, Unset):
            text = UNSET
        else:
            text = self.text

        source_types: list[str] | Unset = UNSET
        if not isinstance(self.source_types, Unset):
            source_types = self.source_types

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

        order: str | Unset = UNSET
        if not isinstance(self.order, Unset):
            order = self.order.value

        created_after: None | str | Unset
        if isinstance(self.created_after, Unset):
            created_after = UNSET
        elif isinstance(self.created_after, datetime.datetime):
            created_after = utc_text(self.created_after)
        else:
            created_after = self.created_after

        created_before: None | str | Unset
        if isinstance(self.created_before, Unset):
            created_before = UNSET
        elif isinstance(self.created_before, datetime.datetime):
            created_before = utc_text(self.created_before)
        else:
            created_before = self.created_before

        updated_after: None | str | Unset
        if isinstance(self.updated_after, Unset):
            updated_after = UNSET
        elif isinstance(self.updated_after, datetime.datetime):
            updated_after = utc_text(self.updated_after)
        else:
            updated_after = self.updated_after

        updated_before: None | str | Unset
        if isinstance(self.updated_before, Unset):
            updated_before = UNSET
        elif isinstance(self.updated_before, datetime.datetime):
            updated_before = utc_text(self.updated_before)
        else:
            updated_before = self.updated_before

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        else:
            status = self.status

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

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

        event_type: None | str | Unset
        if isinstance(self.event_type, Unset):
            event_type = UNSET
        else:
            event_type = self.event_type

        signal_type: None | str | Unset
        if isinstance(self.signal_type, Unset):
            signal_type = UNSET
        else:
            signal_type = self.signal_type

        to_captain_id: None | str | Unset
        if isinstance(self.to_captain_id, Unset):
            to_captain_id = UNSET
        else:
            to_captain_id = self.to_captain_id

        unread_only: bool | None | Unset
        if isinstance(self.unread_only, Unset):
            unread_only = UNSET
        else:
            unread_only = self.unread_only

        parent_mission_id: None | str | Unset
        if isinstance(self.parent_mission_id, Unset):
            parent_mission_id = UNSET
        else:
            parent_mission_id = self.parent_mission_id

        roots_only: bool | None | Unset
        if isinstance(self.roots_only, Unset):
            roots_only = UNSET
        else:
            roots_only = self.roots_only

        waiting_gate: None | str | Unset
        if isinstance(self.waiting_gate, Unset):
            waiting_gate = UNSET
        elif isinstance(self.waiting_gate, MissionWaitGateEnum):
            waiting_gate = self.waiting_gate.value
        else:
            waiting_gate = self.waiting_gate

        max_concurrency: int | None | Unset
        if isinstance(self.max_concurrency, Unset):
            max_concurrency = UNSET
        else:
            max_concurrency = self.max_concurrency

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        conversation_id: None | str | Unset
        if isinstance(self.conversation_id, Unset):
            conversation_id = UNSET
        else:
            conversation_id = self.conversation_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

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
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if environment_id is not UNSET:
            field_dict["EnvironmentId"] = environment_id
        if deployment_id is not UNSET:
            field_dict["DeploymentId"] = deployment_id
        if incident_id is not UNSET:
            field_dict["IncidentId"] = incident_id
        if postmortem_only is not UNSET:
            field_dict["PostmortemOnly"] = postmortem_only
        if exclude_read_requests is not UNSET:
            field_dict["ExcludeReadRequests"] = exclude_read_requests
        if actor is not UNSET:
            field_dict["Actor"] = actor
        if text is not UNSET:
            field_dict["Text"] = text
        if source_types is not UNSET:
            field_dict["SourceTypes"] = source_types
        if from_utc is not UNSET:
            field_dict["FromUtc"] = from_utc
        if to_utc is not UNSET:
            field_dict["ToUtc"] = to_utc
        if order is not UNSET:
            field_dict["Order"] = order
        if created_after is not UNSET:
            field_dict["CreatedAfter"] = created_after
        if created_before is not UNSET:
            field_dict["CreatedBefore"] = created_before
        if updated_after is not UNSET:
            field_dict["UpdatedAfter"] = updated_after
        if updated_before is not UNSET:
            field_dict["UpdatedBefore"] = updated_before
        if status is not UNSET:
            field_dict["Status"] = status
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if event_type is not UNSET:
            field_dict["EventType"] = event_type
        if signal_type is not UNSET:
            field_dict["SignalType"] = signal_type
        if to_captain_id is not UNSET:
            field_dict["ToCaptainId"] = to_captain_id
        if unread_only is not UNSET:
            field_dict["UnreadOnly"] = unread_only
        if parent_mission_id is not UNSET:
            field_dict["ParentMissionId"] = parent_mission_id
        if roots_only is not UNSET:
            field_dict["RootsOnly"] = roots_only
        if waiting_gate is not UNSET:
            field_dict["WaitingGate"] = waiting_gate
        if max_concurrency is not UNSET:
            field_dict["MaxConcurrency"] = max_concurrency
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if conversation_id is not UNSET:
            field_dict["ConversationId"] = conversation_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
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

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

        def _parse_environment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_id = _parse_environment_id(d.pop("EnvironmentId", UNSET))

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

        postmortem_only = d.pop("PostmortemOnly", UNSET)

        exclude_read_requests = d.pop("ExcludeReadRequests", UNSET)

        def _parse_actor(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        actor = _parse_actor(d.pop("Actor", UNSET))

        def _parse_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        text = _parse_text(d.pop("Text", UNSET))

        source_types = cast(list[str], d.pop("SourceTypes", UNSET))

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

        _order = d.pop("Order", UNSET)
        order: EnumerationOrderEnum | Unset
        if isinstance(_order, Unset):
            order = UNSET
        else:
            order = EnumerationOrderEnum(_order)

        def _parse_created_after(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                created_after_type_0 = datetime.datetime.fromisoformat(data)

                return created_after_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        created_after = _parse_created_after(d.pop("CreatedAfter", UNSET))

        def _parse_created_before(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                created_before_type_0 = datetime.datetime.fromisoformat(data)

                return created_before_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        created_before = _parse_created_before(d.pop("CreatedBefore", UNSET))

        def _parse_updated_after(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                updated_after_type_0 = datetime.datetime.fromisoformat(data)

                return updated_after_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        updated_after = _parse_updated_after(d.pop("UpdatedAfter", UNSET))

        def _parse_updated_before(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                updated_before_type_0 = datetime.datetime.fromisoformat(data)

                return updated_before_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        updated_before = _parse_updated_before(d.pop("UpdatedBefore", UNSET))

        def _parse_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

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

        def _parse_event_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        event_type = _parse_event_type(d.pop("EventType", UNSET))

        def _parse_signal_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        signal_type = _parse_signal_type(d.pop("SignalType", UNSET))

        def _parse_to_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        to_captain_id = _parse_to_captain_id(d.pop("ToCaptainId", UNSET))

        def _parse_unread_only(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        unread_only = _parse_unread_only(d.pop("UnreadOnly", UNSET))

        def _parse_parent_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_mission_id = _parse_parent_mission_id(d.pop("ParentMissionId", UNSET))

        def _parse_roots_only(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        roots_only = _parse_roots_only(d.pop("RootsOnly", UNSET))

        def _parse_waiting_gate(data: object) -> MissionWaitGateEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                waiting_gate_type_0 = MissionWaitGateEnum(data)

                return waiting_gate_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionWaitGateEnum | None | Unset, data)

        waiting_gate = _parse_waiting_gate(d.pop("WaitingGate", UNSET))

        def _parse_max_concurrency(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_concurrency = _parse_max_concurrency(d.pop("MaxConcurrency", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conversation_id = _parse_conversation_id(d.pop("ConversationId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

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

        historical_timeline_query = cls(
            objective_id=objective_id,
            environment_id=environment_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            postmortem_only=postmortem_only,
            exclude_read_requests=exclude_read_requests,
            actor=actor,
            text=text,
            source_types=source_types,
            from_utc=from_utc,
            to_utc=to_utc,
            order=order,
            created_after=created_after,
            created_before=created_before,
            updated_after=updated_after,
            updated_before=updated_before,
            status=status,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            employee=employee,
            voyage_id=voyage_id,
            mission_id=mission_id,
            event_type=event_type,
            signal_type=signal_type,
            to_captain_id=to_captain_id,
            unread_only=unread_only,
            parent_mission_id=parent_mission_id,
            roots_only=roots_only,
            waiting_gate=waiting_gate,
            max_concurrency=max_concurrency,
            login_id=login_id,
            lineage_id=lineage_id,
            conversation_id=conversation_id,
            user_id=user_id,
            tenant_id=tenant_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        historical_timeline_query.additional_properties = d
        return historical_timeline_query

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

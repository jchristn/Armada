from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.enumeration_order_enum import EnumerationOrderEnum
from ..models.memory_scope_enum import MemoryScopeEnum
from ..models.memory_sort_enum import MemorySortEnum
from ..models.memory_type_enum import MemoryTypeEnum
from ..models.mission_wait_gate_enum import MissionWaitGateEnum
from ..models.scope_enum import ScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="EmployeeMemoryEnumerateRequest")

_WIRE_NAMES = camel_names(
    "Reads",
    "Search",
    "Type",
    "Topic",
    "TopicContains",
    "VesselName",
    "SummaryContains",
    "Scope",
    "MinSalience",
    "SortBy",
    "MemoryScope",
    "EmployeeId",
    "Pinned",
    "Key",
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
class EmployeeMemoryEnumerateRequest:
    """
    Attributes:
        reads (bool | None | Unset):
        search (None | str | Unset):
        type_ (MemoryTypeEnum | None | Unset):
        topic (None | str | Unset):
        topic_contains (None | str | Unset):
        vessel_name (None | str | Unset):
        summary_contains (None | str | Unset):
        scope (None | ScopeEnum | Unset):
        min_salience (float | None | Unset):
        sort_by (MemorySortEnum | None | Unset):
        memory_scope (MemoryScopeEnum | None | Unset):
        employee_id (None | str | Unset):
        pinned (bool | None | Unset):
        key (None | str | Unset):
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

    reads: bool | None | Unset = UNSET
    search: None | str | Unset = UNSET
    type_: MemoryTypeEnum | None | Unset = UNSET
    topic: None | str | Unset = UNSET
    topic_contains: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    summary_contains: None | str | Unset = UNSET
    scope: None | ScopeEnum | Unset = UNSET
    min_salience: float | None | Unset = UNSET
    sort_by: MemorySortEnum | None | Unset = UNSET
    memory_scope: MemoryScopeEnum | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    pinned: bool | None | Unset = UNSET
    key: None | str | Unset = UNSET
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
        reads: bool | None | Unset
        if isinstance(self.reads, Unset):
            reads = UNSET
        else:
            reads = self.reads

        search: None | str | Unset
        if isinstance(self.search, Unset):
            search = UNSET
        else:
            search = self.search

        type_: None | str | Unset
        if isinstance(self.type_, Unset):
            type_ = UNSET
        elif isinstance(self.type_, MemoryTypeEnum):
            type_ = self.type_.value
        else:
            type_ = self.type_

        topic: None | str | Unset
        if isinstance(self.topic, Unset):
            topic = UNSET
        else:
            topic = self.topic

        topic_contains: None | str | Unset
        if isinstance(self.topic_contains, Unset):
            topic_contains = UNSET
        else:
            topic_contains = self.topic_contains

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        summary_contains: None | str | Unset
        if isinstance(self.summary_contains, Unset):
            summary_contains = UNSET
        else:
            summary_contains = self.summary_contains

        scope: None | str | Unset
        if isinstance(self.scope, Unset):
            scope = UNSET
        elif isinstance(self.scope, ScopeEnum):
            scope = self.scope.value
        else:
            scope = self.scope

        min_salience: float | None | Unset
        if isinstance(self.min_salience, Unset):
            min_salience = UNSET
        else:
            min_salience = self.min_salience

        sort_by: None | str | Unset
        if isinstance(self.sort_by, Unset):
            sort_by = UNSET
        elif isinstance(self.sort_by, MemorySortEnum):
            sort_by = self.sort_by.value
        else:
            sort_by = self.sort_by

        memory_scope: None | str | Unset
        if isinstance(self.memory_scope, Unset):
            memory_scope = UNSET
        elif isinstance(self.memory_scope, MemoryScopeEnum):
            memory_scope = self.memory_scope.value
        else:
            memory_scope = self.memory_scope

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        pinned: bool | None | Unset
        if isinstance(self.pinned, Unset):
            pinned = UNSET
        else:
            pinned = self.pinned

        key: None | str | Unset
        if isinstance(self.key, Unset):
            key = UNSET
        else:
            key = self.key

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
        if reads is not UNSET:
            field_dict["Reads"] = reads
        if search is not UNSET:
            field_dict["Search"] = search
        if type_ is not UNSET:
            field_dict["Type"] = type_
        if topic is not UNSET:
            field_dict["Topic"] = topic
        if topic_contains is not UNSET:
            field_dict["TopicContains"] = topic_contains
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if summary_contains is not UNSET:
            field_dict["SummaryContains"] = summary_contains
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if min_salience is not UNSET:
            field_dict["MinSalience"] = min_salience
        if sort_by is not UNSET:
            field_dict["SortBy"] = sort_by
        if memory_scope is not UNSET:
            field_dict["MemoryScope"] = memory_scope
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if pinned is not UNSET:
            field_dict["Pinned"] = pinned
        if key is not UNSET:
            field_dict["Key"] = key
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

        def _parse_reads(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        reads = _parse_reads(d.pop("Reads", UNSET))

        def _parse_search(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        search = _parse_search(d.pop("Search", UNSET))

        def _parse_type_(data: object) -> MemoryTypeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                type_type_0 = MemoryTypeEnum(data)

                return type_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MemoryTypeEnum | None | Unset, data)

        type_ = _parse_type_(d.pop("Type", UNSET))

        def _parse_topic(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        topic = _parse_topic(d.pop("Topic", UNSET))

        def _parse_topic_contains(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        topic_contains = _parse_topic_contains(d.pop("TopicContains", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_summary_contains(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary_contains = _parse_summary_contains(d.pop("SummaryContains", UNSET))

        def _parse_scope(data: object) -> None | ScopeEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                scope_type_0 = ScopeEnum(data)

                return scope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ScopeEnum | Unset, data)

        scope = _parse_scope(d.pop("Scope", UNSET))

        def _parse_min_salience(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        min_salience = _parse_min_salience(d.pop("MinSalience", UNSET))

        def _parse_sort_by(data: object) -> MemorySortEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                sort_by_type_0 = MemorySortEnum(data)

                return sort_by_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MemorySortEnum | None | Unset, data)

        sort_by = _parse_sort_by(d.pop("SortBy", UNSET))

        def _parse_memory_scope(data: object) -> MemoryScopeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                memory_scope_type_0 = MemoryScopeEnum(data)

                return memory_scope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MemoryScopeEnum | None | Unset, data)

        memory_scope = _parse_memory_scope(d.pop("MemoryScope", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_pinned(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        pinned = _parse_pinned(d.pop("Pinned", UNSET))

        def _parse_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key = _parse_key(d.pop("Key", UNSET))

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

        employee_memory_enumerate_request = cls(
            reads=reads,
            search=search,
            type_=type_,
            topic=topic,
            topic_contains=topic_contains,
            vessel_name=vessel_name,
            summary_contains=summary_contains,
            scope=scope,
            min_salience=min_salience,
            sort_by=sort_by,
            memory_scope=memory_scope,
            employee_id=employee_id,
            pinned=pinned,
            key=key,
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

        employee_memory_enumerate_request.additional_properties = d
        return employee_memory_enumerate_request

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

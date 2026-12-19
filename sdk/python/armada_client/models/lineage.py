from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.lineage_root_kind_enum import LineageRootKindEnum
from ..models.lineage_state_enum import LineageStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.lineage_person import LineagePerson


T = TypeVar("T", bound="Lineage")

_WIRE_NAMES = camel_names(
    "Id",
    "RootKind",
    "RootLineageId",
    "OriginHop",
    "OriginDepth",
    "State",
    "TurnCount",
    "MissionCount",
    "HighestHop",
    "GreatestDepth",
    "CreatedUtc",
    "LastActivityUtc",
    "People",
    "Direct",
    "TenantId",
    "Title",
    "RootReference",
    "RootEmployeeId",
    "CausedByLineageId",
    "ClosedUtc",
    "ClosedByUserId",
    "TraceParent",
)


@_attrs_define
class Lineage:
    """
    Attributes:
        id (str):
        root_kind (LineageRootKindEnum):
        root_lineage_id (str):
        origin_hop (int):
        origin_depth (int):
        state (LineageStateEnum):
        turn_count (int):
        mission_count (int):
        highest_hop (int):
        greatest_depth (int):
        created_utc (datetime.datetime):
        last_activity_utc (datetime.datetime):
        people (list[LineagePerson]):
        direct (bool):
        tenant_id (None | str | Unset):
        title (None | str | Unset):
        root_reference (None | str | Unset):
        root_employee_id (None | str | Unset):
        caused_by_lineage_id (None | str | Unset):
        closed_utc (datetime.datetime | None | Unset):
        closed_by_user_id (None | str | Unset):
        trace_parent (None | str | Unset):
    """

    id: str
    root_kind: LineageRootKindEnum
    root_lineage_id: str
    origin_hop: int
    origin_depth: int
    state: LineageStateEnum
    turn_count: int
    mission_count: int
    highest_hop: int
    greatest_depth: int
    created_utc: datetime.datetime
    last_activity_utc: datetime.datetime
    people: list[LineagePerson]
    direct: bool
    tenant_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    root_reference: None | str | Unset = UNSET
    root_employee_id: None | str | Unset = UNSET
    caused_by_lineage_id: None | str | Unset = UNSET
    closed_utc: datetime.datetime | None | Unset = UNSET
    closed_by_user_id: None | str | Unset = UNSET
    trace_parent: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        root_kind = self.root_kind.value

        root_lineage_id = self.root_lineage_id

        origin_hop = self.origin_hop

        origin_depth = self.origin_depth

        state = self.state.value

        turn_count = self.turn_count

        mission_count = self.mission_count

        highest_hop = self.highest_hop

        greatest_depth = self.greatest_depth

        created_utc = utc_text(self.created_utc)

        last_activity_utc = utc_text(self.last_activity_utc)

        people = []
        for people_item_data in self.people:
            people_item = people_item_data.to_dict()
            people.append(people_item)

        direct = self.direct

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        root_reference: None | str | Unset
        if isinstance(self.root_reference, Unset):
            root_reference = UNSET
        else:
            root_reference = self.root_reference

        root_employee_id: None | str | Unset
        if isinstance(self.root_employee_id, Unset):
            root_employee_id = UNSET
        else:
            root_employee_id = self.root_employee_id

        caused_by_lineage_id: None | str | Unset
        if isinstance(self.caused_by_lineage_id, Unset):
            caused_by_lineage_id = UNSET
        else:
            caused_by_lineage_id = self.caused_by_lineage_id

        closed_utc: None | str | Unset
        if isinstance(self.closed_utc, Unset):
            closed_utc = UNSET
        elif isinstance(self.closed_utc, datetime.datetime):
            closed_utc = utc_text(self.closed_utc)
        else:
            closed_utc = self.closed_utc

        closed_by_user_id: None | str | Unset
        if isinstance(self.closed_by_user_id, Unset):
            closed_by_user_id = UNSET
        else:
            closed_by_user_id = self.closed_by_user_id

        trace_parent: None | str | Unset
        if isinstance(self.trace_parent, Unset):
            trace_parent = UNSET
        else:
            trace_parent = self.trace_parent

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "RootKind": root_kind,
                "RootLineageId": root_lineage_id,
                "OriginHop": origin_hop,
                "OriginDepth": origin_depth,
                "State": state,
                "TurnCount": turn_count,
                "MissionCount": mission_count,
                "HighestHop": highest_hop,
                "GreatestDepth": greatest_depth,
                "CreatedUtc": created_utc,
                "LastActivityUtc": last_activity_utc,
                "People": people,
                "Direct": direct,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if title is not UNSET:
            field_dict["Title"] = title
        if root_reference is not UNSET:
            field_dict["RootReference"] = root_reference
        if root_employee_id is not UNSET:
            field_dict["RootEmployeeId"] = root_employee_id
        if caused_by_lineage_id is not UNSET:
            field_dict["CausedByLineageId"] = caused_by_lineage_id
        if closed_utc is not UNSET:
            field_dict["ClosedUtc"] = closed_utc
        if closed_by_user_id is not UNSET:
            field_dict["ClosedByUserId"] = closed_by_user_id
        if trace_parent is not UNSET:
            field_dict["TraceParent"] = trace_parent

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.lineage_person import LineagePerson  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        root_kind = LineageRootKindEnum(d.pop("RootKind"))

        root_lineage_id = d.pop("RootLineageId")

        origin_hop = d.pop("OriginHop")

        origin_depth = d.pop("OriginDepth")

        state = LineageStateEnum(d.pop("State"))

        turn_count = d.pop("TurnCount")

        mission_count = d.pop("MissionCount")

        highest_hop = d.pop("HighestHop")

        greatest_depth = d.pop("GreatestDepth")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_activity_utc = datetime.datetime.fromisoformat(d.pop("LastActivityUtc"))

        people = []
        _people = d.pop("People")
        for people_item_data in _people:
            people_item = LineagePerson.from_dict(people_item_data)

            people.append(people_item)

        direct = d.pop("Direct")

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_root_reference(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        root_reference = _parse_root_reference(d.pop("RootReference", UNSET))

        def _parse_root_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        root_employee_id = _parse_root_employee_id(d.pop("RootEmployeeId", UNSET))

        def _parse_caused_by_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        caused_by_lineage_id = _parse_caused_by_lineage_id(d.pop("CausedByLineageId", UNSET))

        def _parse_closed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                closed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return closed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        closed_utc = _parse_closed_utc(d.pop("ClosedUtc", UNSET))

        def _parse_closed_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        closed_by_user_id = _parse_closed_by_user_id(d.pop("ClosedByUserId", UNSET))

        def _parse_trace_parent(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        trace_parent = _parse_trace_parent(d.pop("TraceParent", UNSET))

        lineage = cls(
            id=id,
            root_kind=root_kind,
            root_lineage_id=root_lineage_id,
            origin_hop=origin_hop,
            origin_depth=origin_depth,
            state=state,
            turn_count=turn_count,
            mission_count=mission_count,
            highest_hop=highest_hop,
            greatest_depth=greatest_depth,
            created_utc=created_utc,
            last_activity_utc=last_activity_utc,
            people=people,
            direct=direct,
            tenant_id=tenant_id,
            title=title,
            root_reference=root_reference,
            root_employee_id=root_employee_id,
            caused_by_lineage_id=caused_by_lineage_id,
            closed_utc=closed_utc,
            closed_by_user_id=closed_by_user_id,
            trace_parent=trace_parent,
        )

        lineage.additional_properties = d
        return lineage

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

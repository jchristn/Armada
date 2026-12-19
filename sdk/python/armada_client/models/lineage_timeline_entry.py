from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.lineage_timeline_kind_enum import LineageTimelineKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="LineageTimelineEntry")

_WIRE_NAMES = camel_names(
    "Kind",
    "Id",
    "LineageId",
    "Label",
    "State",
    "StartUtc",
    "EmployeeId",
    "EmployeeName",
    "Hop",
    "Depth",
    "EndUtc",
)


@_attrs_define
class LineageTimelineEntry:
    """
    Attributes:
        kind (LineageTimelineKindEnum):
        id (str):
        lineage_id (str):
        label (str):
        state (str):
        start_utc (datetime.datetime):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        hop (int | None | Unset):
        depth (int | None | Unset):
        end_utc (datetime.datetime | None | Unset):
    """

    kind: LineageTimelineKindEnum
    id: str
    lineage_id: str
    label: str
    state: str
    start_utc: datetime.datetime
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    hop: int | None | Unset = UNSET
    depth: int | None | Unset = UNSET
    end_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        id = self.id

        lineage_id = self.lineage_id

        label = self.label

        state = self.state

        start_utc = utc_text(self.start_utc)

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        hop: int | None | Unset
        if isinstance(self.hop, Unset):
            hop = UNSET
        else:
            hop = self.hop

        depth: int | None | Unset
        if isinstance(self.depth, Unset):
            depth = UNSET
        else:
            depth = self.depth

        end_utc: None | str | Unset
        if isinstance(self.end_utc, Unset):
            end_utc = UNSET
        elif isinstance(self.end_utc, datetime.datetime):
            end_utc = utc_text(self.end_utc)
        else:
            end_utc = self.end_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Id": id,
                "LineageId": lineage_id,
                "Label": label,
                "State": state,
                "StartUtc": start_utc,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if hop is not UNSET:
            field_dict["Hop"] = hop
        if depth is not UNSET:
            field_dict["Depth"] = depth
        if end_utc is not UNSET:
            field_dict["EndUtc"] = end_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = LineageTimelineKindEnum(d.pop("Kind"))

        id = d.pop("Id")

        lineage_id = d.pop("LineageId")

        label = d.pop("Label")

        state = d.pop("State")

        start_utc = datetime.datetime.fromisoformat(d.pop("StartUtc"))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_hop(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        hop = _parse_hop(d.pop("Hop", UNSET))

        def _parse_depth(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        depth = _parse_depth(d.pop("Depth", UNSET))

        def _parse_end_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                end_utc_type_0 = datetime.datetime.fromisoformat(data)

                return end_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        end_utc = _parse_end_utc(d.pop("EndUtc", UNSET))

        lineage_timeline_entry = cls(
            kind=kind,
            id=id,
            lineage_id=lineage_id,
            label=label,
            state=state,
            start_utc=start_utc,
            employee_id=employee_id,
            employee_name=employee_name,
            hop=hop,
            depth=depth,
            end_utc=end_utc,
        )

        lineage_timeline_entry.additional_properties = d
        return lineage_timeline_entry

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

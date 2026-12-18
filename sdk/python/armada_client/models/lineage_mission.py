from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_status_enum import MissionStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="LineageMission")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Status",
    "Hop",
    "Depth",
    "CreatedUtc",
    "EmployeeId",
    "VoyageId",
)


@_attrs_define
class LineageMission:
    """
    Attributes:
        id (str):
        title (str):
        status (MissionStatusEnum):
        hop (int):
        depth (int):
        created_utc (datetime.datetime):
        employee_id (None | str | Unset):
        voyage_id (None | str | Unset):
    """

    id: str
    title: str
    status: MissionStatusEnum
    hop: int
    depth: int
    created_utc: datetime.datetime
    employee_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        title = self.title

        status = self.status.value

        hop = self.hop

        depth = self.depth

        created_utc = utc_text(self.created_utc)

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Title": title,
                "Status": status,
                "Hop": hop,
                "Depth": depth,
                "CreatedUtc": created_utc,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        status = MissionStatusEnum(d.pop("Status"))

        hop = d.pop("Hop")

        depth = d.pop("Depth")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        lineage_mission = cls(
            id=id,
            title=title,
            status=status,
            hop=hop,
            depth=depth,
            created_utc=created_utc,
            employee_id=employee_id,
            voyage_id=voyage_id,
        )

        lineage_mission.additional_properties = d
        return lineage_mission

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

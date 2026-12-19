from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_status_enum import MissionStatusEnum
from ..wire import camel_names

T = TypeVar("T", bound="ContinuingMission")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Status",
)


@_attrs_define
class ContinuingMission:
    """
    Attributes:
        id (str):
        title (str):
        status (MissionStatusEnum):
    """

    id: str
    title: str
    status: MissionStatusEnum
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        title = self.title

        status = self.status.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Title": title,
                "Status": status,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        status = MissionStatusEnum(d.pop("Status"))

        continuing_mission = cls(
            id=id,
            title=title,
            status=status,
        )

        continuing_mission.additional_properties = d
        return continuing_mission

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

from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="MissionLogPage")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Log",
    "Lines",
    "TotalLines",
)


@_attrs_define
class MissionLogPage:
    """
    Attributes:
        mission_id (str):
        log (str):
        lines (int):
        total_lines (int):
    """

    mission_id: str
    log: str
    lines: int
    total_lines: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_id = self.mission_id

        log = self.log

        lines = self.lines

        total_lines = self.total_lines

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Log": log,
                "Lines": lines,
                "TotalLines": total_lines,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        log = d.pop("Log")

        lines = d.pop("Lines")

        total_lines = d.pop("TotalLines")

        mission_log_page = cls(
            mission_id=mission_id,
            log=log,
            lines=lines,
            total_lines=total_lines,
        )

        mission_log_page.additional_properties = d
        return mission_log_page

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

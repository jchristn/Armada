from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="WorkspaceActiveMission")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Title",
    "Status",
    "ScopedFiles",
    "ScopedFileCount",
)


@_attrs_define
class WorkspaceActiveMission:
    """
    Attributes:
        mission_id (str):
        title (str):
        status (str):
        scoped_files (list[str]):
        scoped_file_count (int):
    """

    mission_id: str
    title: str
    status: str
    scoped_files: list[str]
    scoped_file_count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_id = self.mission_id

        title = self.title

        status = self.status

        scoped_files = self.scoped_files

        scoped_file_count = self.scoped_file_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Title": title,
                "Status": status,
                "ScopedFiles": scoped_files,
                "ScopedFileCount": scoped_file_count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        title = d.pop("Title")

        status = d.pop("Status")

        scoped_files = cast(list[str], d.pop("ScopedFiles"))

        scoped_file_count = d.pop("ScopedFileCount")

        workspace_active_mission = cls(
            mission_id=mission_id,
            title=title,
            status=status,
            scoped_files=scoped_files,
            scoped_file_count=scoped_file_count,
        )

        workspace_active_mission.additional_properties = d
        return workspace_active_mission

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

from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_overlap_kind_enum import MissionOverlapKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="MissionOverlapWarningInput")

_WIRE_NAMES = camel_names(
    "Kind",
    "MissionId",
    "OverlappingMissionId",
    "OverlappingMissionTitle",
    "OverlappingMissionStatus",
    "Directory",
    "HotspotEntryCount",
    "Files",
    "FileCount",
    "Serialized",
    "Message",
)


@_attrs_define
class MissionOverlapWarningInput:
    """
    Attributes:
        kind (MissionOverlapKindEnum | Unset):
        mission_id (None | str | Unset):
        overlapping_mission_id (None | str | Unset):
        overlapping_mission_title (None | str | Unset):
        overlapping_mission_status (None | str | Unset):
        directory (None | str | Unset):
        hotspot_entry_count (int | Unset):
        files (list[str] | Unset):
        file_count (int | Unset):
        serialized (bool | Unset):
        message (str | Unset):
    """

    kind: MissionOverlapKindEnum | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    overlapping_mission_id: None | str | Unset = UNSET
    overlapping_mission_title: None | str | Unset = UNSET
    overlapping_mission_status: None | str | Unset = UNSET
    directory: None | str | Unset = UNSET
    hotspot_entry_count: int | Unset = UNSET
    files: list[str] | Unset = UNSET
    file_count: int | Unset = UNSET
    serialized: bool | Unset = UNSET
    message: str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind: str | Unset = UNSET
        if not isinstance(self.kind, Unset):
            kind = self.kind.value

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        overlapping_mission_id: None | str | Unset
        if isinstance(self.overlapping_mission_id, Unset):
            overlapping_mission_id = UNSET
        else:
            overlapping_mission_id = self.overlapping_mission_id

        overlapping_mission_title: None | str | Unset
        if isinstance(self.overlapping_mission_title, Unset):
            overlapping_mission_title = UNSET
        else:
            overlapping_mission_title = self.overlapping_mission_title

        overlapping_mission_status: None | str | Unset
        if isinstance(self.overlapping_mission_status, Unset):
            overlapping_mission_status = UNSET
        else:
            overlapping_mission_status = self.overlapping_mission_status

        directory: None | str | Unset
        if isinstance(self.directory, Unset):
            directory = UNSET
        else:
            directory = self.directory

        hotspot_entry_count = self.hotspot_entry_count

        files: list[str] | Unset = UNSET
        if not isinstance(self.files, Unset):
            files = self.files

        file_count = self.file_count

        serialized = self.serialized

        message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if overlapping_mission_id is not UNSET:
            field_dict["OverlappingMissionId"] = overlapping_mission_id
        if overlapping_mission_title is not UNSET:
            field_dict["OverlappingMissionTitle"] = overlapping_mission_title
        if overlapping_mission_status is not UNSET:
            field_dict["OverlappingMissionStatus"] = overlapping_mission_status
        if directory is not UNSET:
            field_dict["Directory"] = directory
        if hotspot_entry_count is not UNSET:
            field_dict["HotspotEntryCount"] = hotspot_entry_count
        if files is not UNSET:
            field_dict["Files"] = files
        if file_count is not UNSET:
            field_dict["FileCount"] = file_count
        if serialized is not UNSET:
            field_dict["Serialized"] = serialized
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _kind = d.pop("Kind", UNSET)
        kind: MissionOverlapKindEnum | Unset
        if isinstance(_kind, Unset):
            kind = UNSET
        else:
            kind = MissionOverlapKindEnum(_kind)

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_overlapping_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        overlapping_mission_id = _parse_overlapping_mission_id(d.pop("OverlappingMissionId", UNSET))

        def _parse_overlapping_mission_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        overlapping_mission_title = _parse_overlapping_mission_title(d.pop("OverlappingMissionTitle", UNSET))

        def _parse_overlapping_mission_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        overlapping_mission_status = _parse_overlapping_mission_status(d.pop("OverlappingMissionStatus", UNSET))

        def _parse_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        directory = _parse_directory(d.pop("Directory", UNSET))

        hotspot_entry_count = d.pop("HotspotEntryCount", UNSET)

        files = cast(list[str], d.pop("Files", UNSET))

        file_count = d.pop("FileCount", UNSET)

        serialized = d.pop("Serialized", UNSET)

        message = d.pop("Message", UNSET)

        mission_overlap_warning_input = cls(
            kind=kind,
            mission_id=mission_id,
            overlapping_mission_id=overlapping_mission_id,
            overlapping_mission_title=overlapping_mission_title,
            overlapping_mission_status=overlapping_mission_status,
            directory=directory,
            hotspot_entry_count=hotspot_entry_count,
            files=files,
            file_count=file_count,
            serialized=serialized,
            message=message,
        )

        mission_overlap_warning_input.additional_properties = d
        return mission_overlap_warning_input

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

from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_resolution_enum import BlackBoxResolutionEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxSimilarEntry")

_WIRE_NAMES = camel_names(
    "EntryId",
    "CreatedUtc",
    "Resolution",
    "MissionId",
    "MissionTitle",
    "ResolutionNote",
)


@_attrs_define
class BlackBoxSimilarEntry:
    """
    Attributes:
        entry_id (str):
        created_utc (datetime.datetime):
        resolution (BlackBoxResolutionEnum):
        mission_id (None | str | Unset):
        mission_title (None | str | Unset):
        resolution_note (None | str | Unset):
    """

    entry_id: str
    created_utc: datetime.datetime
    resolution: BlackBoxResolutionEnum
    mission_id: None | str | Unset = UNSET
    mission_title: None | str | Unset = UNSET
    resolution_note: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        entry_id = self.entry_id

        created_utc = utc_text(self.created_utc)

        resolution = self.resolution.value

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        mission_title: None | str | Unset
        if isinstance(self.mission_title, Unset):
            mission_title = UNSET
        else:
            mission_title = self.mission_title

        resolution_note: None | str | Unset
        if isinstance(self.resolution_note, Unset):
            resolution_note = UNSET
        else:
            resolution_note = self.resolution_note

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EntryId": entry_id,
                "CreatedUtc": created_utc,
                "Resolution": resolution,
            }
        )
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if mission_title is not UNSET:
            field_dict["MissionTitle"] = mission_title
        if resolution_note is not UNSET:
            field_dict["ResolutionNote"] = resolution_note

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        entry_id = d.pop("EntryId")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        resolution = BlackBoxResolutionEnum(d.pop("Resolution"))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_mission_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_title = _parse_mission_title(d.pop("MissionTitle", UNSET))

        def _parse_resolution_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        resolution_note = _parse_resolution_note(d.pop("ResolutionNote", UNSET))

        black_box_similar_entry = cls(
            entry_id=entry_id,
            created_utc=created_utc,
            resolution=resolution,
            mission_id=mission_id,
            mission_title=mission_title,
            resolution_note=resolution_note,
        )

        black_box_similar_entry.additional_properties = d
        return black_box_similar_entry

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

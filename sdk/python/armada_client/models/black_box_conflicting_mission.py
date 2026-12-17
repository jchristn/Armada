from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxConflictingMission")

_WIRE_NAMES = camel_names(
    "OverlappingFiles",
    "OverlappingFileTotal",
    "IsOutsideArmada",
    "MissionId",
    "Title",
    "CommitHash",
    "LandedUtc",
    "Author",
)


@_attrs_define
class BlackBoxConflictingMission:
    """
    Attributes:
        overlapping_files (list[str]):
        overlapping_file_total (int):
        is_outside_armada (bool):
        mission_id (None | str | Unset):
        title (None | str | Unset):
        commit_hash (None | str | Unset):
        landed_utc (datetime.datetime | None | Unset):
        author (None | str | Unset):
    """

    overlapping_files: list[str]
    overlapping_file_total: int
    is_outside_armada: bool
    mission_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    landed_utc: datetime.datetime | None | Unset = UNSET
    author: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        overlapping_files = self.overlapping_files

        overlapping_file_total = self.overlapping_file_total

        is_outside_armada = self.is_outside_armada

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        landed_utc: None | str | Unset
        if isinstance(self.landed_utc, Unset):
            landed_utc = UNSET
        elif isinstance(self.landed_utc, datetime.datetime):
            landed_utc = utc_text(self.landed_utc)
        else:
            landed_utc = self.landed_utc

        author: None | str | Unset
        if isinstance(self.author, Unset):
            author = UNSET
        else:
            author = self.author

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "OverlappingFiles": overlapping_files,
                "OverlappingFileTotal": overlapping_file_total,
                "IsOutsideArmada": is_outside_armada,
            }
        )
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if title is not UNSET:
            field_dict["Title"] = title
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if landed_utc is not UNSET:
            field_dict["LandedUtc"] = landed_utc
        if author is not UNSET:
            field_dict["Author"] = author

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        overlapping_files = cast(list[str], d.pop("OverlappingFiles"))

        overlapping_file_total = d.pop("OverlappingFileTotal")

        is_outside_armada = d.pop("IsOutsideArmada")

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_landed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                landed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return landed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        landed_utc = _parse_landed_utc(d.pop("LandedUtc", UNSET))

        def _parse_author(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author = _parse_author(d.pop("Author", UNSET))

        black_box_conflicting_mission = cls(
            overlapping_files=overlapping_files,
            overlapping_file_total=overlapping_file_total,
            is_outside_armada=is_outside_armada,
            mission_id=mission_id,
            title=title,
            commit_hash=commit_hash,
            landed_utc=landed_utc,
            author=author,
        )

        black_box_conflicting_mission.additional_properties = d
        return black_box_conflicting_mission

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

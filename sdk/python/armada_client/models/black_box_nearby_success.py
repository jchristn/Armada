from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxNearbySuccess")

_WIRE_NAMES = camel_names(
    "SuccessId",
    "MissionId",
    "LandedUtc",
    "HoursFromFailure",
    "OverlappingFiles",
    "OverlappingFileCount",
    "MissionTitle",
    "BaseCommit",
    "TargetCommit",
    "RunMs",
)


@_attrs_define
class BlackBoxNearbySuccess:
    """
    Attributes:
        success_id (str):
        mission_id (str):
        landed_utc (datetime.datetime):
        hours_from_failure (float):
        overlapping_files (list[str]):
        overlapping_file_count (int):
        mission_title (None | str | Unset):
        base_commit (None | str | Unset):
        target_commit (None | str | Unset):
        run_ms (int | None | Unset):
    """

    success_id: str
    mission_id: str
    landed_utc: datetime.datetime
    hours_from_failure: float
    overlapping_files: list[str]
    overlapping_file_count: int
    mission_title: None | str | Unset = UNSET
    base_commit: None | str | Unset = UNSET
    target_commit: None | str | Unset = UNSET
    run_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        success_id = self.success_id

        mission_id = self.mission_id

        landed_utc = utc_text(self.landed_utc)

        hours_from_failure = self.hours_from_failure

        overlapping_files = self.overlapping_files

        overlapping_file_count = self.overlapping_file_count

        mission_title: None | str | Unset
        if isinstance(self.mission_title, Unset):
            mission_title = UNSET
        else:
            mission_title = self.mission_title

        base_commit: None | str | Unset
        if isinstance(self.base_commit, Unset):
            base_commit = UNSET
        else:
            base_commit = self.base_commit

        target_commit: None | str | Unset
        if isinstance(self.target_commit, Unset):
            target_commit = UNSET
        else:
            target_commit = self.target_commit

        run_ms: int | None | Unset
        if isinstance(self.run_ms, Unset):
            run_ms = UNSET
        else:
            run_ms = self.run_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SuccessId": success_id,
                "MissionId": mission_id,
                "LandedUtc": landed_utc,
                "HoursFromFailure": hours_from_failure,
                "OverlappingFiles": overlapping_files,
                "OverlappingFileCount": overlapping_file_count,
            }
        )
        if mission_title is not UNSET:
            field_dict["MissionTitle"] = mission_title
        if base_commit is not UNSET:
            field_dict["BaseCommit"] = base_commit
        if target_commit is not UNSET:
            field_dict["TargetCommit"] = target_commit
        if run_ms is not UNSET:
            field_dict["RunMs"] = run_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        success_id = d.pop("SuccessId")

        mission_id = d.pop("MissionId")

        landed_utc = datetime.datetime.fromisoformat(d.pop("LandedUtc"))

        hours_from_failure = d.pop("HoursFromFailure")

        overlapping_files = cast(list[str], d.pop("OverlappingFiles"))

        overlapping_file_count = d.pop("OverlappingFileCount")

        def _parse_mission_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_title = _parse_mission_title(d.pop("MissionTitle", UNSET))

        def _parse_base_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        base_commit = _parse_base_commit(d.pop("BaseCommit", UNSET))

        def _parse_target_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_commit = _parse_target_commit(d.pop("TargetCommit", UNSET))

        def _parse_run_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        run_ms = _parse_run_ms(d.pop("RunMs", UNSET))

        black_box_nearby_success = cls(
            success_id=success_id,
            mission_id=mission_id,
            landed_utc=landed_utc,
            hours_from_failure=hours_from_failure,
            overlapping_files=overlapping_files,
            overlapping_file_count=overlapping_file_count,
            mission_title=mission_title,
            base_commit=base_commit,
            target_commit=target_commit,
            run_ms=run_ms,
        )

        black_box_nearby_success.additional_properties = d
        return black_box_nearby_success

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

from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxHotspot")

_WIRE_NAMES = camel_names(
    "Directory",
    "FileCount",
    "EntryCount",
    "VesselId",
    "LastSeenUtc",
)


@_attrs_define
class BlackBoxHotspot:
    """
    Attributes:
        directory (str):
        file_count (int):
        entry_count (int):
        vessel_id (None | str | Unset):
        last_seen_utc (datetime.datetime | None | Unset):
    """

    directory: str
    file_count: int
    entry_count: int
    vessel_id: None | str | Unset = UNSET
    last_seen_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        directory = self.directory

        file_count = self.file_count

        entry_count = self.entry_count

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        last_seen_utc: None | str | Unset
        if isinstance(self.last_seen_utc, Unset):
            last_seen_utc = UNSET
        elif isinstance(self.last_seen_utc, datetime.datetime):
            last_seen_utc = utc_text(self.last_seen_utc)
        else:
            last_seen_utc = self.last_seen_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Directory": directory,
                "FileCount": file_count,
                "EntryCount": entry_count,
            }
        )
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if last_seen_utc is not UNSET:
            field_dict["LastSeenUtc"] = last_seen_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        directory = d.pop("Directory")

        file_count = d.pop("FileCount")

        entry_count = d.pop("EntryCount")

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_last_seen_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_seen_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_seen_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_seen_utc = _parse_last_seen_utc(d.pop("LastSeenUtc", UNSET))

        black_box_hotspot = cls(
            directory=directory,
            file_count=file_count,
            entry_count=entry_count,
            vessel_id=vessel_id,
            last_seen_utc=last_seen_utc,
        )

        black_box_hotspot.additional_properties = d
        return black_box_hotspot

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

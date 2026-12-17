from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="VesselReservation")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Directory",
    "MissionId",
    "HotspotEntryCount",
    "FileCount",
    "SinceUtc",
    "MissionTitle",
    "MissionStatus",
)


@_attrs_define
class VesselReservation:
    """
    Attributes:
        vessel_id (str):
        directory (str):
        mission_id (str):
        hotspot_entry_count (int):
        file_count (int):
        since_utc (datetime.datetime):
        mission_title (None | str | Unset):
        mission_status (None | str | Unset):
    """

    vessel_id: str
    directory: str
    mission_id: str
    hotspot_entry_count: int
    file_count: int
    since_utc: datetime.datetime
    mission_title: None | str | Unset = UNSET
    mission_status: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        directory = self.directory

        mission_id = self.mission_id

        hotspot_entry_count = self.hotspot_entry_count

        file_count = self.file_count

        since_utc = utc_text(self.since_utc)

        mission_title: None | str | Unset
        if isinstance(self.mission_title, Unset):
            mission_title = UNSET
        else:
            mission_title = self.mission_title

        mission_status: None | str | Unset
        if isinstance(self.mission_status, Unset):
            mission_status = UNSET
        else:
            mission_status = self.mission_status

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "Directory": directory,
                "MissionId": mission_id,
                "HotspotEntryCount": hotspot_entry_count,
                "FileCount": file_count,
                "SinceUtc": since_utc,
            }
        )
        if mission_title is not UNSET:
            field_dict["MissionTitle"] = mission_title
        if mission_status is not UNSET:
            field_dict["MissionStatus"] = mission_status

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        directory = d.pop("Directory")

        mission_id = d.pop("MissionId")

        hotspot_entry_count = d.pop("HotspotEntryCount")

        file_count = d.pop("FileCount")

        since_utc = datetime.datetime.fromisoformat(d.pop("SinceUtc"))

        def _parse_mission_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_title = _parse_mission_title(d.pop("MissionTitle", UNSET))

        def _parse_mission_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_status = _parse_mission_status(d.pop("MissionStatus", UNSET))

        vessel_reservation = cls(
            vessel_id=vessel_id,
            directory=directory,
            mission_id=mission_id,
            hotspot_entry_count=hotspot_entry_count,
            file_count=file_count,
            since_utc=since_utc,
            mission_title=mission_title,
            mission_status=mission_status,
        )

        vessel_reservation.additional_properties = d
        return vessel_reservation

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

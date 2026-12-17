from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselVoyageSlotUsage")

_WIRE_NAMES = camel_names(
    "Title",
    "RunningMissions",
    "PendingMissions",
    "VoyageId",
    "MissionId",
)


@_attrs_define
class VesselVoyageSlotUsage:
    """
    Attributes:
        title (str):
        running_missions (int):
        pending_missions (int):
        voyage_id (None | str | Unset):
        mission_id (None | str | Unset):
    """

    title: str
    running_missions: int
    pending_missions: int
    voyage_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        title = self.title

        running_missions = self.running_missions

        pending_missions = self.pending_missions

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Title": title,
                "RunningMissions": running_missions,
                "PendingMissions": pending_missions,
            }
        )
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        title = d.pop("Title")

        running_missions = d.pop("RunningMissions")

        pending_missions = d.pop("PendingMissions")

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        vessel_voyage_slot_usage = cls(
            title=title,
            running_missions=running_missions,
            pending_missions=pending_missions,
            voyage_id=voyage_id,
            mission_id=mission_id,
        )

        vessel_voyage_slot_usage.additional_properties = d
        return vessel_voyage_slot_usage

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

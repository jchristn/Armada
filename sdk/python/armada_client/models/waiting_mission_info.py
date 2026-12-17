from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_wait_gate_enum import MissionWaitGateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="WaitingMissionInfo")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Title",
    "Gate",
    "WaitingSinceUtc",
    "WaitedSeconds",
    "VoyageId",
    "Detail",
)


@_attrs_define
class WaitingMissionInfo:
    """
    Attributes:
        mission_id (str):
        title (str):
        gate (MissionWaitGateEnum):
        waiting_since_utc (datetime.datetime):
        waited_seconds (float):
        voyage_id (None | str | Unset):
        detail (None | str | Unset):
    """

    mission_id: str
    title: str
    gate: MissionWaitGateEnum
    waiting_since_utc: datetime.datetime
    waited_seconds: float
    voyage_id: None | str | Unset = UNSET
    detail: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_id = self.mission_id

        title = self.title

        gate = self.gate.value

        waiting_since_utc = utc_text(self.waiting_since_utc)

        waited_seconds = self.waited_seconds

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        detail: None | str | Unset
        if isinstance(self.detail, Unset):
            detail = UNSET
        else:
            detail = self.detail

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Title": title,
                "Gate": gate,
                "WaitingSinceUtc": waiting_since_utc,
                "WaitedSeconds": waited_seconds,
            }
        )
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if detail is not UNSET:
            field_dict["Detail"] = detail

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        title = d.pop("Title")

        gate = MissionWaitGateEnum(d.pop("Gate"))

        waiting_since_utc = datetime.datetime.fromisoformat(d.pop("WaitingSinceUtc"))

        waited_seconds = d.pop("WaitedSeconds")

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detail = _parse_detail(d.pop("Detail", UNSET))

        waiting_mission_info = cls(
            mission_id=mission_id,
            title=title,
            gate=gate,
            waiting_since_utc=waiting_since_utc,
            waited_seconds=waited_seconds,
            voyage_id=voyage_id,
            detail=detail,
        )

        waiting_mission_info.additional_properties = d
        return waiting_mission_info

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

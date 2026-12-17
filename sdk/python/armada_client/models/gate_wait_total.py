from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_wait_gate_enum import MissionWaitGateEnum
from ..wire import camel_names

T = TypeVar("T", bound="GateWaitTotal")

_WIRE_NAMES = camel_names(
    "Gate",
    "Seconds",
    "Missions",
)


@_attrs_define
class GateWaitTotal:
    """
    Attributes:
        gate (MissionWaitGateEnum):
        seconds (float):
        missions (int):
    """

    gate: MissionWaitGateEnum
    seconds: float
    missions: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        gate = self.gate.value

        seconds = self.seconds

        missions = self.missions

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Gate": gate,
                "Seconds": seconds,
                "Missions": missions,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        gate = MissionWaitGateEnum(d.pop("Gate"))

        seconds = d.pop("Seconds")

        missions = d.pop("Missions")

        gate_wait_total = cls(
            gate=gate,
            seconds=seconds,
            missions=missions,
        )

        gate_wait_total.additional_properties = d
        return gate_wait_total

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

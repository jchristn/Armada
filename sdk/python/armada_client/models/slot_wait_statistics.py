from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="SlotWaitStatistics")

_WIRE_NAMES = camel_names(
    "WindowHours",
    "Missions",
    "P50Seconds",
    "P95Seconds",
    "MaxSeconds",
)


@_attrs_define
class SlotWaitStatistics:
    """
    Attributes:
        window_hours (int):
        missions (int):
        p50_seconds (float | None | Unset):
        p95_seconds (float | None | Unset):
        max_seconds (float | None | Unset):
    """

    window_hours: int
    missions: int
    p50_seconds: float | None | Unset = UNSET
    p95_seconds: float | None | Unset = UNSET
    max_seconds: float | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        window_hours = self.window_hours

        missions = self.missions

        p50_seconds: float | None | Unset
        if isinstance(self.p50_seconds, Unset):
            p50_seconds = UNSET
        else:
            p50_seconds = self.p50_seconds

        p95_seconds: float | None | Unset
        if isinstance(self.p95_seconds, Unset):
            p95_seconds = UNSET
        else:
            p95_seconds = self.p95_seconds

        max_seconds: float | None | Unset
        if isinstance(self.max_seconds, Unset):
            max_seconds = UNSET
        else:
            max_seconds = self.max_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "WindowHours": window_hours,
                "Missions": missions,
            }
        )
        if p50_seconds is not UNSET:
            field_dict["P50Seconds"] = p50_seconds
        if p95_seconds is not UNSET:
            field_dict["P95Seconds"] = p95_seconds
        if max_seconds is not UNSET:
            field_dict["MaxSeconds"] = max_seconds

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        window_hours = d.pop("WindowHours")

        missions = d.pop("Missions")

        def _parse_p50_seconds(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        p50_seconds = _parse_p50_seconds(d.pop("P50Seconds", UNSET))

        def _parse_p95_seconds(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        p95_seconds = _parse_p95_seconds(d.pop("P95Seconds", UNSET))

        def _parse_max_seconds(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        max_seconds = _parse_max_seconds(d.pop("MaxSeconds", UNSET))

        slot_wait_statistics = cls(
            window_hours=window_hours,
            missions=missions,
            p50_seconds=p50_seconds,
            p95_seconds=p95_seconds,
            max_seconds=max_seconds,
        )

        slot_wait_statistics.additional_properties = d
        return slot_wait_statistics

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

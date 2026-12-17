from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.captain_stage_speed import CaptainStageSpeed


T = TypeVar("T", bound="StageSpeedReport")

_WIRE_NAMES = camel_names(
    "Window",
    "MinimumSamples",
    "SlowFactor",
    "Captains",
    "ComputedUtc",
)


@_attrs_define
class StageSpeedReport:
    """
    Attributes:
        window (int):
        minimum_samples (int):
        slow_factor (int):
        captains (list[CaptainStageSpeed]):
        computed_utc (datetime.datetime):
    """

    window: int
    minimum_samples: int
    slow_factor: int
    captains: list[CaptainStageSpeed]
    computed_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        window = self.window

        minimum_samples = self.minimum_samples

        slow_factor = self.slow_factor

        captains = []
        for captains_item_data in self.captains:
            captains_item = captains_item_data.to_dict()
            captains.append(captains_item)

        computed_utc = utc_text(self.computed_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Window": window,
                "MinimumSamples": minimum_samples,
                "SlowFactor": slow_factor,
                "Captains": captains,
                "ComputedUtc": computed_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_stage_speed import CaptainStageSpeed  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        window = d.pop("Window")

        minimum_samples = d.pop("MinimumSamples")

        slow_factor = d.pop("SlowFactor")

        captains = []
        _captains = d.pop("Captains")
        for captains_item_data in _captains:
            captains_item = CaptainStageSpeed.from_dict(captains_item_data)

            captains.append(captains_item)

        computed_utc = datetime.datetime.fromisoformat(d.pop("ComputedUtc"))

        stage_speed_report = cls(
            window=window,
            minimum_samples=minimum_samples,
            slow_factor=slow_factor,
            captains=captains,
            computed_utc=computed_utc,
        )

        stage_speed_report.additional_properties = d
        return stage_speed_report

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

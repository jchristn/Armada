from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.gate_wait_total import GateWaitTotal


T = TypeVar("T", bound="ConcurrencyMetricsBucket")

_WIRE_NAMES = camel_names(
    "StartUtc",
    "MissionsWaiting",
    "ByGate",
)


@_attrs_define
class ConcurrencyMetricsBucket:
    """
    Attributes:
        start_utc (datetime.datetime):
        missions_waiting (int):
        by_gate (list[GateWaitTotal]):
    """

    start_utc: datetime.datetime
    missions_waiting: int
    by_gate: list[GateWaitTotal]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        start_utc = utc_text(self.start_utc)

        missions_waiting = self.missions_waiting

        by_gate = []
        for by_gate_item_data in self.by_gate:
            by_gate_item = by_gate_item_data.to_dict()
            by_gate.append(by_gate_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "StartUtc": start_utc,
                "MissionsWaiting": missions_waiting,
                "ByGate": by_gate,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.gate_wait_total import GateWaitTotal  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        start_utc = datetime.datetime.fromisoformat(d.pop("StartUtc"))

        missions_waiting = d.pop("MissionsWaiting")

        by_gate = []
        _by_gate = d.pop("ByGate")
        for by_gate_item_data in _by_gate:
            by_gate_item = GateWaitTotal.from_dict(by_gate_item_data)

            by_gate.append(by_gate_item)

        concurrency_metrics_bucket = cls(
            start_utc=start_utc,
            missions_waiting=missions_waiting,
            by_gate=by_gate,
        )

        concurrency_metrics_bucket.additional_properties = d
        return concurrency_metrics_bucket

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

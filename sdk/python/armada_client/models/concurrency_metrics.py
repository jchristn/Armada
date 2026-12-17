from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.concurrency_metrics_bucket import ConcurrencyMetricsBucket
    from ..models.gate_wait_total import GateWaitTotal
    from ..models.slot_wait_statistics import SlotWaitStatistics


T = TypeVar("T", bound="ConcurrencyMetrics")

_WIRE_NAMES = camel_names(
    "FromUtc",
    "ToUtc",
    "BucketSeconds",
    "SlotWait",
    "ByGate",
    "Buckets",
    "Truncated",
    "VesselId",
    "CaptainId",
)


@_attrs_define
class ConcurrencyMetrics:
    """
    Attributes:
        from_utc (datetime.datetime):
        to_utc (datetime.datetime):
        bucket_seconds (int):
        slot_wait (SlotWaitStatistics):
        by_gate (list[GateWaitTotal]):
        buckets (list[ConcurrencyMetricsBucket]):
        truncated (bool):
        vessel_id (None | str | Unset):
        captain_id (None | str | Unset):
    """

    from_utc: datetime.datetime
    to_utc: datetime.datetime
    bucket_seconds: int
    slot_wait: SlotWaitStatistics
    by_gate: list[GateWaitTotal]
    buckets: list[ConcurrencyMetricsBucket]
    truncated: bool
    vessel_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from_utc = utc_text(self.from_utc)

        to_utc = utc_text(self.to_utc)

        bucket_seconds = self.bucket_seconds

        slot_wait = self.slot_wait.to_dict()

        by_gate = []
        for by_gate_item_data in self.by_gate:
            by_gate_item = by_gate_item_data.to_dict()
            by_gate.append(by_gate_item)

        buckets = []
        for buckets_item_data in self.buckets:
            buckets_item = buckets_item_data.to_dict()
            buckets.append(buckets_item)

        truncated = self.truncated

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "FromUtc": from_utc,
                "ToUtc": to_utc,
                "BucketSeconds": bucket_seconds,
                "SlotWait": slot_wait,
                "ByGate": by_gate,
                "Buckets": buckets,
                "Truncated": truncated,
            }
        )
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.concurrency_metrics_bucket import ConcurrencyMetricsBucket  # noqa: PLC0415
        from ..models.gate_wait_total import GateWaitTotal  # noqa: PLC0415
        from ..models.slot_wait_statistics import SlotWaitStatistics  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        from_utc = datetime.datetime.fromisoformat(d.pop("FromUtc"))

        to_utc = datetime.datetime.fromisoformat(d.pop("ToUtc"))

        bucket_seconds = d.pop("BucketSeconds")

        slot_wait = SlotWaitStatistics.from_dict(d.pop("SlotWait"))

        by_gate = []
        _by_gate = d.pop("ByGate")
        for by_gate_item_data in _by_gate:
            by_gate_item = GateWaitTotal.from_dict(by_gate_item_data)

            by_gate.append(by_gate_item)

        buckets = []
        _buckets = d.pop("Buckets")
        for buckets_item_data in _buckets:
            buckets_item = ConcurrencyMetricsBucket.from_dict(buckets_item_data)

            buckets.append(buckets_item)

        truncated = d.pop("Truncated")

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        concurrency_metrics = cls(
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_seconds=bucket_seconds,
            slot_wait=slot_wait,
            by_gate=by_gate,
            buckets=buckets,
            truncated=truncated,
            vessel_id=vessel_id,
            captain_id=captain_id,
        )

        concurrency_metrics.additional_properties = d
        return concurrency_metrics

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

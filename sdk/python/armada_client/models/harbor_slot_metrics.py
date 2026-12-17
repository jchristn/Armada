from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.concurrency_bucket import ConcurrencyBucket


T = TypeVar("T", bound="HarborSlotMetrics")

_WIRE_NAMES = camel_names(
    "MaxConcurrentJobs",
    "Buckets",
    "Peak",
    "Average",
)


@_attrs_define
class HarborSlotMetrics:
    """
    Attributes:
        max_concurrent_jobs (int):
        buckets (list[ConcurrencyBucket]):
        peak (int):
        average (float):
    """

    max_concurrent_jobs: int
    buckets: list[ConcurrencyBucket]
    peak: int
    average: float
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        max_concurrent_jobs = self.max_concurrent_jobs

        buckets = []
        for buckets_item_data in self.buckets:
            buckets_item = buckets_item_data.to_dict()
            buckets.append(buckets_item)

        peak = self.peak

        average = self.average

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MaxConcurrentJobs": max_concurrent_jobs,
                "Buckets": buckets,
                "Peak": peak,
                "Average": average,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.concurrency_bucket import ConcurrencyBucket  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        max_concurrent_jobs = d.pop("MaxConcurrentJobs")

        buckets = []
        _buckets = d.pop("Buckets")
        for buckets_item_data in _buckets:
            buckets_item = ConcurrencyBucket.from_dict(buckets_item_data)

            buckets.append(buckets_item)

        peak = d.pop("Peak")

        average = d.pop("Average")

        harbor_slot_metrics = cls(
            max_concurrent_jobs=max_concurrent_jobs,
            buckets=buckets,
            peak=peak,
            average=average,
        )

        harbor_slot_metrics.additional_properties = d
        return harbor_slot_metrics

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

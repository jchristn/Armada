from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.harbor_token_bucket import HarborTokenBucket
    from ..models.harbor_token_series import HarborTokenSeries


T = TypeVar("T", bound="HarborTokenMetrics")

_WIRE_NAMES = camel_names(
    "Buckets",
    "Series",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "TotalTokens",
    "RecordCount",
    "EstimatedCount",
)


@_attrs_define
class HarborTokenMetrics:
    """
    Attributes:
        buckets (list[HarborTokenBucket]):
        series (list[HarborTokenSeries]):
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        total_tokens (int):
        record_count (int):
        estimated_count (int):
    """

    buckets: list[HarborTokenBucket]
    series: list[HarborTokenSeries]
    input_tokens: int
    output_tokens: int
    cached_tokens: int
    total_tokens: int
    record_count: int
    estimated_count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        buckets = []
        for buckets_item_data in self.buckets:
            buckets_item = buckets_item_data.to_dict()
            buckets.append(buckets_item)

        series = []
        for series_item_data in self.series:
            series_item = series_item_data.to_dict()
            series.append(series_item)

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        total_tokens = self.total_tokens

        record_count = self.record_count

        estimated_count = self.estimated_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Buckets": buckets,
                "Series": series,
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "TotalTokens": total_tokens,
                "RecordCount": record_count,
                "EstimatedCount": estimated_count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.harbor_token_bucket import HarborTokenBucket  # noqa: PLC0415
        from ..models.harbor_token_series import HarborTokenSeries  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        buckets = []
        _buckets = d.pop("Buckets")
        for buckets_item_data in _buckets:
            buckets_item = HarborTokenBucket.from_dict(buckets_item_data)

            buckets.append(buckets_item)

        series = []
        _series = d.pop("Series")
        for series_item_data in _series:
            series_item = HarborTokenSeries.from_dict(series_item_data)

            series.append(series_item)

        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        total_tokens = d.pop("TotalTokens")

        record_count = d.pop("RecordCount")

        estimated_count = d.pop("EstimatedCount")

        harbor_token_metrics = cls(
            buckets=buckets,
            series=series,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            total_tokens=total_tokens,
            record_count=record_count,
            estimated_count=estimated_count,
        )

        harbor_token_metrics.additional_properties = d
        return harbor_token_metrics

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

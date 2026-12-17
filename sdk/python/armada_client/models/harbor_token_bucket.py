from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.harbor_token_series import HarborTokenSeries


T = TypeVar("T", bound="HarborTokenBucket")

_WIRE_NAMES = camel_names(
    "BucketStartUtc",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "TotalTokens",
    "Series",
)


@_attrs_define
class HarborTokenBucket:
    """
    Attributes:
        bucket_start_utc (datetime.datetime):
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        total_tokens (int):
        series (list[HarborTokenSeries]):
    """

    bucket_start_utc: datetime.datetime
    input_tokens: int
    output_tokens: int
    cached_tokens: int
    total_tokens: int
    series: list[HarborTokenSeries]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        bucket_start_utc = utc_text(self.bucket_start_utc)

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        total_tokens = self.total_tokens

        series = []
        for series_item_data in self.series:
            series_item = series_item_data.to_dict()
            series.append(series_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BucketStartUtc": bucket_start_utc,
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "TotalTokens": total_tokens,
                "Series": series,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.harbor_token_series import HarborTokenSeries  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        bucket_start_utc = datetime.datetime.fromisoformat(d.pop("BucketStartUtc"))

        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        total_tokens = d.pop("TotalTokens")

        series = []
        _series = d.pop("Series")
        for series_item_data in _series:
            series_item = HarborTokenSeries.from_dict(series_item_data)

            series.append(series_item)

        harbor_token_bucket = cls(
            bucket_start_utc=bucket_start_utc,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            total_tokens=total_tokens,
            series=series,
        )

        harbor_token_bucket.additional_properties = d
        return harbor_token_bucket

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

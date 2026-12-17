from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="HarborTokenSeries")

_WIRE_NAMES = camel_names(
    "Runtime",
    "Model",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "TotalTokens",
    "IsOther",
    "SeriesCount",
)


@_attrs_define
class HarborTokenSeries:
    """
    Attributes:
        runtime (str):
        model (str):
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        total_tokens (int):
        is_other (bool):
        series_count (int):
    """

    runtime: str
    model: str
    input_tokens: int
    output_tokens: int
    cached_tokens: int
    total_tokens: int
    is_other: bool
    series_count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        runtime = self.runtime

        model = self.model

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        total_tokens = self.total_tokens

        is_other = self.is_other

        series_count = self.series_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Runtime": runtime,
                "Model": model,
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "TotalTokens": total_tokens,
                "IsOther": is_other,
                "SeriesCount": series_count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        runtime = d.pop("Runtime")

        model = d.pop("Model")

        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        total_tokens = d.pop("TotalTokens")

        is_other = d.pop("IsOther")

        series_count = d.pop("SeriesCount")

        harbor_token_series = cls(
            runtime=runtime,
            model=model,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            total_tokens=total_tokens,
            is_other=is_other,
            series_count=series_count,
        )

        harbor_token_series.additional_properties = d
        return harbor_token_series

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

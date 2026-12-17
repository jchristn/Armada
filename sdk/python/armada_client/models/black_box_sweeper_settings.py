from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxSweeperSettings")

_WIRE_NAMES = camel_names(
    "IntervalSeconds",
    "PageSize",
    "MaxEnrichmentAttempts",
)


@_attrs_define
class BlackBoxSweeperSettings:
    """
    Attributes:
        interval_seconds (int):
        page_size (int):
        max_enrichment_attempts (int):
    """

    interval_seconds: int
    page_size: int
    max_enrichment_attempts: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        interval_seconds = self.interval_seconds

        page_size = self.page_size

        max_enrichment_attempts = self.max_enrichment_attempts

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "IntervalSeconds": interval_seconds,
                "PageSize": page_size,
                "MaxEnrichmentAttempts": max_enrichment_attempts,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        interval_seconds = d.pop("IntervalSeconds")

        page_size = d.pop("PageSize")

        max_enrichment_attempts = d.pop("MaxEnrichmentAttempts")

        black_box_sweeper_settings = cls(
            interval_seconds=interval_seconds,
            page_size=page_size,
            max_enrichment_attempts=max_enrichment_attempts,
        )

        black_box_sweeper_settings.additional_properties = d
        return black_box_sweeper_settings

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

from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxSweeperSettingsInput")

_WIRE_NAMES = camel_names(
    "IntervalSeconds",
    "PageSize",
    "MaxEnrichmentAttempts",
)


@_attrs_define
class BlackBoxSweeperSettingsInput:
    """
    Attributes:
        interval_seconds (int | Unset):
        page_size (int | Unset):
        max_enrichment_attempts (int | Unset):
    """

    interval_seconds: int | Unset = UNSET
    page_size: int | Unset = UNSET
    max_enrichment_attempts: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        interval_seconds = self.interval_seconds

        page_size = self.page_size

        max_enrichment_attempts = self.max_enrichment_attempts

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if interval_seconds is not UNSET:
            field_dict["IntervalSeconds"] = interval_seconds
        if page_size is not UNSET:
            field_dict["PageSize"] = page_size
        if max_enrichment_attempts is not UNSET:
            field_dict["MaxEnrichmentAttempts"] = max_enrichment_attempts

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        interval_seconds = d.pop("IntervalSeconds", UNSET)

        page_size = d.pop("PageSize", UNSET)

        max_enrichment_attempts = d.pop("MaxEnrichmentAttempts", UNSET)

        black_box_sweeper_settings_input = cls(
            interval_seconds=interval_seconds,
            page_size=page_size,
            max_enrichment_attempts=max_enrichment_attempts,
        )

        black_box_sweeper_settings_input.additional_properties = d
        return black_box_sweeper_settings_input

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

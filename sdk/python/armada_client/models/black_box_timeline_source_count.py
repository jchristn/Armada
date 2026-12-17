from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_timeline_source_enum import BlackBoxTimelineSourceEnum
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxTimelineSourceCount")

_WIRE_NAMES = camel_names(
    "Source",
    "Count",
    "Truncated",
)


@_attrs_define
class BlackBoxTimelineSourceCount:
    """
    Attributes:
        source (BlackBoxTimelineSourceEnum):
        count (int):
        truncated (bool):
    """

    source: BlackBoxTimelineSourceEnum
    count: int
    truncated: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        source = self.source.value

        count = self.count

        truncated = self.truncated

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Source": source,
                "Count": count,
                "Truncated": truncated,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        source = BlackBoxTimelineSourceEnum(d.pop("Source"))

        count = d.pop("Count")

        truncated = d.pop("Truncated")

        black_box_timeline_source_count = cls(
            source=source,
            count=count,
            truncated=truncated,
        )

        black_box_timeline_source_count.additional_properties = d
        return black_box_timeline_source_count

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

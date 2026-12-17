from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_bundle_format_enum import BlackBoxBundleFormatEnum
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxBundleResult")

_WIRE_NAMES = camel_names(
    "Format",
    "EntryCount",
    "FingerprintCount",
    "Content",
    "Truncated",
)


@_attrs_define
class BlackBoxBundleResult:
    """
    Attributes:
        format_ (BlackBoxBundleFormatEnum):
        entry_count (int):
        fingerprint_count (int):
        content (str):
        truncated (bool):
    """

    format_: BlackBoxBundleFormatEnum
    entry_count: int
    fingerprint_count: int
    content: str
    truncated: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        format_ = self.format_.value

        entry_count = self.entry_count

        fingerprint_count = self.fingerprint_count

        content = self.content

        truncated = self.truncated

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Format": format_,
                "EntryCount": entry_count,
                "FingerprintCount": fingerprint_count,
                "Content": content,
                "Truncated": truncated,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        format_ = BlackBoxBundleFormatEnum(d.pop("Format"))

        entry_count = d.pop("EntryCount")

        fingerprint_count = d.pop("FingerprintCount")

        content = d.pop("Content")

        truncated = d.pop("Truncated")

        black_box_bundle_result = cls(
            format_=format_,
            entry_count=entry_count,
            fingerprint_count=fingerprint_count,
            content=content,
            truncated=truncated,
        )

        black_box_bundle_result.additional_properties = d
        return black_box_bundle_result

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

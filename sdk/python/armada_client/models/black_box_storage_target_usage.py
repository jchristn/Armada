from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_storage_target_enum import BlackBoxStorageTargetEnum
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxStorageTargetUsage")

_WIRE_NAMES = camel_names(
    "Target",
    "Entries",
    "Bytes",
)


@_attrs_define
class BlackBoxStorageTargetUsage:
    """
    Attributes:
        target (BlackBoxStorageTargetEnum):
        entries (int):
        bytes_ (int):
    """

    target: BlackBoxStorageTargetEnum
    entries: int
    bytes_: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        target = self.target.value

        entries = self.entries

        bytes_ = self.bytes_

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Target": target,
                "Entries": entries,
                "Bytes": bytes_,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        target = BlackBoxStorageTargetEnum(d.pop("Target"))

        entries = d.pop("Entries")

        bytes_ = d.pop("Bytes")

        black_box_storage_target_usage = cls(
            target=target,
            entries=entries,
            bytes_=bytes_,
        )

        black_box_storage_target_usage.additional_properties = d
        return black_box_storage_target_usage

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

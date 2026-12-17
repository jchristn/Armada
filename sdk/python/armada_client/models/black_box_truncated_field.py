from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxTruncatedField")

_WIRE_NAMES = camel_names(
    "Field",
    "OriginalSize",
    "KeptSize",
    "Unit",
)


@_attrs_define
class BlackBoxTruncatedField:
    """
    Attributes:
        field (str):
        original_size (int):
        kept_size (int):
        unit (str):
    """

    field: str
    original_size: int
    kept_size: int
    unit: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        field = self.field

        original_size = self.original_size

        kept_size = self.kept_size

        unit = self.unit

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Field": field,
                "OriginalSize": original_size,
                "KeptSize": kept_size,
                "Unit": unit,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        field = d.pop("Field")

        original_size = d.pop("OriginalSize")

        kept_size = d.pop("KeptSize")

        unit = d.pop("Unit")

        black_box_truncated_field = cls(
            field=field,
            original_size=original_size,
            kept_size=kept_size,
            unit=unit,
        )

        black_box_truncated_field.additional_properties = d
        return black_box_truncated_field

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

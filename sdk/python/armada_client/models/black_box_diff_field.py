from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxDiffField")

_WIRE_NAMES = camel_names(
    "Section",
    "Field",
    "Value",
    "OtherValue",
)


@_attrs_define
class BlackBoxDiffField:
    """
    Attributes:
        section (str):
        field (str):
        value (None | str | Unset):
        other_value (None | str | Unset):
    """

    section: str
    field: str
    value: None | str | Unset = UNSET
    other_value: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        section = self.section

        field = self.field

        value: None | str | Unset
        if isinstance(self.value, Unset):
            value = UNSET
        else:
            value = self.value

        other_value: None | str | Unset
        if isinstance(self.other_value, Unset):
            other_value = UNSET
        else:
            other_value = self.other_value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Section": section,
                "Field": field,
            }
        )
        if value is not UNSET:
            field_dict["Value"] = value
        if other_value is not UNSET:
            field_dict["OtherValue"] = other_value

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        section = d.pop("Section")

        field = d.pop("Field")

        def _parse_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        value = _parse_value(d.pop("Value", UNSET))

        def _parse_other_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        other_value = _parse_other_value(d.pop("OtherValue", UNSET))

        black_box_diff_field = cls(
            section=section,
            field=field,
            value=value,
            other_value=other_value,
        )

        black_box_diff_field.additional_properties = d
        return black_box_diff_field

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

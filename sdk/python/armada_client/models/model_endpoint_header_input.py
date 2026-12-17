from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelEndpointHeaderInput")

_WIRE_NAMES = camel_names(
    "Name",
    "value",
    "HasValue",
)


@_attrs_define
class ModelEndpointHeaderInput:
    """
    Attributes:
        name (str | Unset):
        value (None | str | Unset):
        has_value (bool | Unset):
    """

    name: str | Unset = UNSET
    value: None | str | Unset = UNSET
    has_value: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        value: None | str | Unset
        if isinstance(self.value, Unset):
            value = UNSET
        else:
            value = self.value

        has_value = self.has_value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if value is not UNSET:
            field_dict["value"] = value
        if has_value is not UNSET:
            field_dict["HasValue"] = has_value

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name", UNSET)

        def _parse_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        value = _parse_value(d.pop("value", UNSET))

        has_value = d.pop("HasValue", UNSET)

        model_endpoint_header_input = cls(
            name=name,
            value=value,
            has_value=has_value,
        )

        model_endpoint_header_input.additional_properties = d
        return model_endpoint_header_input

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

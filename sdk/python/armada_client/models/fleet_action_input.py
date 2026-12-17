from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FleetActionInput")

_WIRE_NAMES = camel_names(
    "Name",
    "Type",
    "Required",
    "AllowedValues",
    "Default",
    "Description",
)


@_attrs_define
class FleetActionInput:
    """
    Attributes:
        name (str):
        type_ (str):
        required (bool):
        allowed_values (list[str]):
        default (None | str | Unset):
        description (None | str | Unset):
    """

    name: str
    type_: str
    required: bool
    allowed_values: list[str]
    default: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        type_ = self.type_

        required = self.required

        allowed_values = self.allowed_values

        default: None | str | Unset
        if isinstance(self.default, Unset):
            default = UNSET
        else:
            default = self.default

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Type": type_,
                "Required": required,
                "AllowedValues": allowed_values,
            }
        )
        if default is not UNSET:
            field_dict["Default"] = default
        if description is not UNSET:
            field_dict["Description"] = description

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        type_ = d.pop("Type")

        required = d.pop("Required")

        allowed_values = cast(list[str], d.pop("AllowedValues"))

        def _parse_default(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default = _parse_default(d.pop("Default", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        fleet_action_input = cls(
            name=name,
            type_=type_,
            required=required,
            allowed_values=allowed_values,
            default=default,
            description=description,
        )

        fleet_action_input.additional_properties = d
        return fleet_action_input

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

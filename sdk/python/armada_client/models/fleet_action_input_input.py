from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FleetActionInputInput")

_WIRE_NAMES = camel_names(
    "Name",
    "Type",
    "Required",
    "Default",
    "AllowedValues",
    "Description",
)


@_attrs_define
class FleetActionInputInput:
    """
    Attributes:
        name (str | Unset):
        type_ (str | Unset):
        required (bool | Unset):
        default (None | str | Unset):
        allowed_values (list[str] | Unset):
        description (None | str | Unset):
    """

    name: str | Unset = UNSET
    type_: str | Unset = UNSET
    required: bool | Unset = UNSET
    default: None | str | Unset = UNSET
    allowed_values: list[str] | Unset = UNSET
    description: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        type_ = self.type_

        required = self.required

        default: None | str | Unset
        if isinstance(self.default, Unset):
            default = UNSET
        else:
            default = self.default

        allowed_values: list[str] | Unset = UNSET
        if not isinstance(self.allowed_values, Unset):
            allowed_values = self.allowed_values

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if type_ is not UNSET:
            field_dict["Type"] = type_
        if required is not UNSET:
            field_dict["Required"] = required
        if default is not UNSET:
            field_dict["Default"] = default
        if allowed_values is not UNSET:
            field_dict["AllowedValues"] = allowed_values
        if description is not UNSET:
            field_dict["Description"] = description

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name", UNSET)

        type_ = d.pop("Type", UNSET)

        required = d.pop("Required", UNSET)

        def _parse_default(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default = _parse_default(d.pop("Default", UNSET))

        allowed_values = cast(list[str], d.pop("AllowedValues", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        fleet_action_input_input = cls(
            name=name,
            type_=type_,
            required=required,
            default=default,
            allowed_values=allowed_values,
            description=description,
        )

        fleet_action_input_input.additional_properties = d
        return fleet_action_input_input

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

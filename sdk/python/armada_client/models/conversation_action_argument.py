from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ConversationActionArgument")

_WIRE_NAMES = camel_names(
    "Name",
    "Label",
    "Type",
    "Required",
    "Description",
    "DefaultValue",
)


@_attrs_define
class ConversationActionArgument:
    """
    Attributes:
        name (str):
        label (str):
        type_ (str):
        required (bool):
        description (None | str | Unset):
        default_value (None | str | Unset):
    """

    name: str
    label: str
    type_: str
    required: bool
    description: None | str | Unset = UNSET
    default_value: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        label = self.label

        type_ = self.type_

        required = self.required

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        default_value: None | str | Unset
        if isinstance(self.default_value, Unset):
            default_value = UNSET
        else:
            default_value = self.default_value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Label": label,
                "Type": type_,
                "Required": required,
            }
        )
        if description is not UNSET:
            field_dict["Description"] = description
        if default_value is not UNSET:
            field_dict["DefaultValue"] = default_value

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        label = d.pop("Label")

        type_ = d.pop("Type")

        required = d.pop("Required")

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_default_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default_value = _parse_default_value(d.pop("DefaultValue", UNSET))

        conversation_action_argument = cls(
            name=name,
            label=label,
            type_=type_,
            required=required,
            description=description,
            default_value=default_value,
        )

        conversation_action_argument.additional_properties = d
        return conversation_action_argument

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

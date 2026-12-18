from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ConversationBlackBoxFollowUp")

_WIRE_NAMES = camel_names(
    "Name",
    "Label",
    "Description",
    "ToolName",
    "ArgumentsText",
    "Prompt",
)


@_attrs_define
class ConversationBlackBoxFollowUp:
    """
    Attributes:
        name (str):
        label (str):
        description (None | str | Unset):
        tool_name (None | str | Unset):
        arguments_text (None | str | Unset):
        prompt (None | str | Unset):
    """

    name: str
    label: str
    description: None | str | Unset = UNSET
    tool_name: None | str | Unset = UNSET
    arguments_text: None | str | Unset = UNSET
    prompt: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        label = self.label

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        tool_name: None | str | Unset
        if isinstance(self.tool_name, Unset):
            tool_name = UNSET
        else:
            tool_name = self.tool_name

        arguments_text: None | str | Unset
        if isinstance(self.arguments_text, Unset):
            arguments_text = UNSET
        else:
            arguments_text = self.arguments_text

        prompt: None | str | Unset
        if isinstance(self.prompt, Unset):
            prompt = UNSET
        else:
            prompt = self.prompt

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Label": label,
            }
        )
        if description is not UNSET:
            field_dict["Description"] = description
        if tool_name is not UNSET:
            field_dict["ToolName"] = tool_name
        if arguments_text is not UNSET:
            field_dict["ArgumentsText"] = arguments_text
        if prompt is not UNSET:
            field_dict["Prompt"] = prompt

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        label = d.pop("Label")

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_tool_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tool_name = _parse_tool_name(d.pop("ToolName", UNSET))

        def _parse_arguments_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        arguments_text = _parse_arguments_text(d.pop("ArgumentsText", UNSET))

        def _parse_prompt(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt = _parse_prompt(d.pop("Prompt", UNSET))

        conversation_black_box_follow_up = cls(
            name=name,
            label=label,
            description=description,
            tool_name=tool_name,
            arguments_text=arguments_text,
            prompt=prompt,
        )

        conversation_black_box_follow_up.additional_properties = d
        return conversation_black_box_follow_up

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

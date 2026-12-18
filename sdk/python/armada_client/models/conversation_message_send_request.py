from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ConversationMessageSendRequest")

_WIRE_NAMES = camel_names(
    "Content",
    "ShowThinking",
)


@_attrs_define
class ConversationMessageSendRequest:
    """
    Attributes:
        content (str | Unset):
        show_thinking (bool | None | Unset):
    """

    content: str | Unset = UNSET
    show_thinking: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        content = self.content

        show_thinking: bool | None | Unset
        if isinstance(self.show_thinking, Unset):
            show_thinking = UNSET
        else:
            show_thinking = self.show_thinking

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if content is not UNSET:
            field_dict["Content"] = content
        if show_thinking is not UNSET:
            field_dict["ShowThinking"] = show_thinking

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        content = d.pop("Content", UNSET)

        def _parse_show_thinking(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        show_thinking = _parse_show_thinking(d.pop("ShowThinking", UNSET))

        conversation_message_send_request = cls(
            content=content,
            show_thinking=show_thinking,
        )

        conversation_message_send_request.additional_properties = d
        return conversation_message_send_request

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

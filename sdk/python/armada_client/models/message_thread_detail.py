from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.agent_message import AgentMessage
    from ..models.message_thread import MessageThread


T = TypeVar("T", bound="MessageThreadDetail")

_WIRE_NAMES = camel_names(
    "Thread",
    "Messages",
)


@_attrs_define
class MessageThreadDetail:
    """
    Attributes:
        thread (MessageThread):
        messages (list[AgentMessage]):
    """

    thread: MessageThread
    messages: list[AgentMessage]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        thread = self.thread.to_dict()

        messages = []
        for messages_item_data in self.messages:
            messages_item = messages_item_data.to_dict()
            messages.append(messages_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Thread": thread,
                "Messages": messages,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.agent_message import AgentMessage  # noqa: PLC0415
        from ..models.message_thread import MessageThread  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        thread = MessageThread.from_dict(d.pop("Thread"))

        messages = []
        _messages = d.pop("Messages")
        for messages_item_data in _messages:
            messages_item = AgentMessage.from_dict(messages_item_data)

            messages.append(messages_item)

        message_thread_detail = cls(
            thread=thread,
            messages=messages,
        )

        message_thread_detail.additional_properties = d
        return message_thread_detail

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
